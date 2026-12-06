# Treasure Map

Version 0.2.0 · [Download](https://github.com/Trudedsec/invokyr-mods/releases/latest/download/InvokyrTreasureMap.zip) · [All mods](../README.md)

An optional add-on for [Room Map](../InvokyrRoomMap/). Treasure you or your teammates spot gets marked on the map, so you can come back for whatever you left behind.

Needs Room Map 0.3.0 or newer. Without Room Map it won't load.

## Features

- Treasure dice, loose treasure and unopened dice boxes get a gold marker with a ping the first time someone sees them.
- It only counts if it's inside your view cone on the map: in view, within Room Map's `SightRange`, and not behind a wall. Whatever's in front of your teammates counts too.
- The marker stays where the treasure was last seen. It goes away as soon as someone picks the treasure up or opens the box, or when you look at the spot and the dice has wandered off.
- Once a player has picked something up it's never marked again, wherever it gets dropped, so treasure carried back to the board doesn't clutter the map.
- The board's own play dice don't count as treasure.

## Installing

1. Install [Room Map](../InvokyrRoomMap/) first.
2. Extract `InvokyrTreasureMap.zip` into the Invokyr folder. The DLL goes in `BepInEx/plugins/InvokyrTreasureMap/`.

To remove it, delete that folder. Room Map keeps working as before.

## Settings

`BepInEx/config/local.invokyr.treasuremap.cfg`

| Section | Setting | Default | What it does |
| --- | --- | --- | --- |
| 1 Treasure | `TreasurePings` | `true` | Mark treasure once it's been seen. |
| 1 Treasure | `TeammateSightings` | `true` | Treasure in front of teammates gets marked too. |
| 1 Treasure | `TreasureItemTypes` | `ScoreTool,DiceTool` | Item types that count as treasure when lying on the floor. |
| 1 Treasure | `NotTreasureTypes` | `DicePlayCube` | Item types that never count, even if their base type is listed above. |
| 1 Treasure | `ShowDiceBoxes` | `true` | Mark unopened dice boxes. |
| 2 Display | `EdgePointers` | `false` | Show treasure outside the minimap as arrows on its edge. |
| 2 Display | `DebugLog` | `false` | Write treasure tracking details to the log. |

Each item type the mod sees is written once to `BepInEx/LogOutput.log` as `Item seen: ...`. Use those names to change `TreasureItemTypes` or `NotTreasureTypes`. How far you can spot treasure and the view cone itself are set in Room Map (`SightRange`, `ShowViewCone`).

Everything runs on your own game, and nothing is sent to other players. Teammates who also have the add-on see the same treasure, as long as one of you spotted it.
