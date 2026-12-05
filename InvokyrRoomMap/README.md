# Room Map

Version 0.2.0 · [Download](https://github.com/Trudedsec/invokyr-mods/releases/latest/download/InvokyrRoomMap.zip) · [All mods](../README.md)

A minimap and full level map for Invokyr. Rooms appear as you explore them, teammates are always shown, and enemies only show up while you can hear them.

## Features

- Corner minimap that turns with you, or stays north-up. Zoom in and out in-game.
- Hold Tab for the full map.
- Rooms you walk into, and the rooms next to them, are revealed. Rooms your teammates explore can count for you too.
- Enemies show while they're within hearing range (a set number of rooms away). Sprinting makes you hear less. When an enemy goes out of range, its marker stays where you last heard it and fades out.
- Mimics get a purple diamond.
- Idols, statues and treasure dice are left off the enemy markers.

## Add-on: Treasure Map

[Treasure Map](../InvokyrTreasureMap/) is an optional add-on that marks treasure on this map once you've spotted it, and shows your view cone. It's a separate download. Room Map doesn't need it, so skip it if you only want the map.

## Installing

1. Install [BepInEx 6 for Unity IL2CPP](https://builds.bepinex.dev/projects/bepinex_be) and start the game once.
2. Extract `InvokyrRoomMap.zip` into the Invokyr folder. The DLL goes in `BepInEx/plugins/InvokyrRoomMap/`.

## Settings

`BepInEx/config/local.invokyr.roommap.cfg`

| Section | Setting | Default | What it does |
| --- | --- | --- | --- |
| 1 Display | `MinimapEnabled` | `true` | Show the corner minimap. |
| 1 Display | `MinimapSize` | `260` | Minimap size in pixels. |
| 1 Display | `MinimapZoom` | `5` | Pixels per metre. |
| 1 Display | `RotateWithPlayer` | `true` | Your facing is always up, or the map stays north-up. |
| 1 Display | `Opacity` | `0.92` | Map opacity (0–1). |
| 1 Display | `RevealWholeLayout` | `false` | Show every room, dimmed, from the start. |
| 2 Keys | `FullMapKey` | `Tab` | Hold for the full map. |
| 2 Keys | `ZoomInKey` / `ZoomOutKey` | `Equals` / `Minus` | Minimap zoom. |
| 3 Tracking | `HearingRoomsWalking` | `1` | How many rooms away you hear enemies while walking. |
| 3 Tracking | `HearingRoomsSprinting` | `0` | How many rooms away you hear enemies while sprinting. |
| 3 Tracking | `ForgetSeconds` | `2` | How long an out-of-range enemy marker takes to fade. |
| 3 Tracking | `ShowTeammates` | `true` | Show teammates. |
| 3 Tracking | `ShareTeammateExploration` | `true` | Rooms your teammates explore count as explored for you. |
| 3 Tracking | `MimicTypes` | `MimicMonsterEntity` | Monster types shown as mimics. |
| 3 Tracking | `MimicAlwaysVisible` | `false` | Show mimics anywhere on the level. |
| 3 Tracking | `IgnoreTypes` / `IgnoreNames` | idols, statues, dice | Monsters never shown. |
| 3 Tracking | `DebugLog` | `false` | Write tracking details to the log. |

Each monster type the mod sees is written once to `BepInEx/LogOutput.log`. Use those names for `MimicTypes` or the ignore lists.

## For modders

Other plugins can draw on the map with `RoomMapApi` (since 0.2.0):

```csharp
[BepInDependency(RoomMapApi.PluginGuid, "0.2.0")]
...
RoomMapApi.RegisterMarkerSource("my.addon", list =>
    list.Add(new MapMarker { Position = pos, Sprite = mySprite, Color = Color.yellow }));
```

Markers can be sized in pixels or metres, rotated, given a ping ring, and drawn above or below Room Map's own markers. Treasure Map uses this.

## Credits

Inspired by [Minimap](https://thunderstore.io/c/repo/p/dig/Minimap/) by dig (R.E.P.O.), with [InvokyrMMap](https://www.nexusmods.com/invokyr/mods/25) by xmmya as a reference. Written for Invokyr from scratch.
