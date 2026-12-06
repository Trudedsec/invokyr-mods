# Room Map

Version 0.3.0 · [Download](https://github.com/Trudedsec/invokyr-mods/releases/latest/download/InvokyrRoomMap.zip) · [All mods](../README.md)

A minimap and full level map for Invokyr. Rooms appear as you explore them, teammates are always shown, and enemies only show up while they're in your view.

## Features

- Corner minimap that turns with you, or stays north-up. Zoom in and out in-game.
- Press F7 to move and resize the minimap: drag it anywhere on screen and scroll to change its size.
- Hold Tab for the full map.
- Rooms you walk into, and the rooms next to them, are revealed. Rooms your teammates explore can count for you too.
- Your view cone is drawn into the map, to scale. Walls cut it off; furniture and loose objects don't.
- Enemies show only while they're in your view cone. When one leaves it, its marker stays where you last saw it and fades out. You can switch to hearing range (a set number of rooms away) or use both.
- Mimics get a purple diamond.
- Treasure dice, statues and the player clones (`CursedPlayer`) are left off the enemy markers.
- The map hides itself during "find your way back" board events, like the final board, so it doesn't give the route away.

## Add-on: Treasure Map

[Treasure Map](../InvokyrTreasureMap/) is an optional add-on that marks treasure on this map once you've spotted it in your view cone. It's a separate download. Room Map doesn't need it, so skip it if you only want the map.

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
| 1 Display | `MinimapX` / `MinimapY` | `-1` | Minimap position as a fraction of the screen. `-1` = top-right corner. Set it with the layout key. |
| 1 Display | `HideOnWayOut` | `true` | Hide the map during "find your way back" board events. |
| 1 Display | `HideDuringEvents` | empty | More board events that hide the map, e.g. `GED_Escape`. |
| 2 Keys | `FullMapKey` | `Tab` | Hold for the full map. |
| 2 Keys | `ZoomInKey` / `ZoomOutKey` | `Equals` / `Minus` | Minimap zoom. |
| 2 Keys | `LayoutKey` | `F7` | Move and resize the minimap. Press again to save. Backspace resets it. |
| 3 Tracking | `HearingRoomsWalking` | `1` | With hearing on: how many rooms away you hear enemies while walking. |
| 3 Tracking | `HearingRoomsSprinting` | `0` | With hearing on: how many rooms away you hear enemies while sprinting. |
| 3 Tracking | `ForgetSeconds` | `2` | How long a marker takes to fade after the enemy leaves your view. |
| 3 Tracking | `ShowTeammates` | `true` | Show teammates. |
| 3 Tracking | `ShareTeammateExploration` | `true` | Rooms your teammates explore count as explored for you. |
| 3 Tracking | `MimicTypes` | `MimicMonsterEntity` | Monster types shown as mimics. |
| 3 Tracking | `MimicAlwaysVisible` | `false` | Show mimics anywhere on the level. |
| 3 Tracking | `IgnoreTypes` / `IgnoreNames` | dice, statues, player clones | Monsters never shown. |
| 3 Tracking | `DebugLog` | `false` | Write tracking details to the log. |
| 4 Vision | `SightRange` | `10` | How far you can see, in metres. |
| 4 Vision | `ShowViewCone` | `true` | Draw your view cone on the map. |
| 4 Vision | `EnemyReveal` | `Sight` | `Sight`, `Hearing` or `SightAndHearing`. |
| 4 Vision | `WallMinHeight` | `1.8` | How tall (metres) something has to be to block your view. Raise it if tall furniture blocks too much. |

Each monster type the mod sees is written once to `BepInEx/LogOutput.log`, and so is every board event that starts. Use those names for `MimicTypes`, the ignore lists or `HideDuringEvents`.

While you're moving the minimap your mouse clicks still reach the game, so do it somewhere safe or with the pause menu open.

## For modders

Other plugins can draw on the map and use the player's view with `RoomMapApi`:

```csharp
[BepInDependency(RoomMapApi.PluginGuid, "0.3.0")]
...
RoomMapApi.RegisterMarkerSource("my.addon", list =>
    list.Add(new MapMarker { Position = pos, Sprite = mySprite, Color = Color.yellow }));

bool seen = RoomMapApi.InSight(pos);                  // in the view cone shown on the map
bool clear = RoomMapApi.LineOfSight(from, to);        // no wall in between
```

Markers can be sized in pixels or metres, rotated, given a ping ring, and drawn above or below Room Map's own markers. Markers came in 0.2.0, the sight calls in 0.3.0. Treasure Map uses both.

## Credits

Inspired by [Minimap](https://thunderstore.io/c/repo/p/dig/Minimap/) by dig (R.E.P.O.), with [InvokyrMMap](https://www.nexusmods.com/invokyr/mods/25) by xmmya as a reference. Written for Invokyr from scratch.
