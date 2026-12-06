# Roadmap

## True top-down map

The goal is a map that looks like the level seen from above, instead of flat coloured floor shapes. It will be a separate mod that plugs into Room Map, the same way Treasure Map does. Skip it and Room Map works as it does now.

### What to expect

- Each room is pictured from straight above the first time you explore it, showing its real floors, furniture and lighting.
- Rooms you haven't explored stay hidden under fog of war, just as they do on the current map.
- Ceilings, fog and lights that would block the view from above are left out of the picture.
- Your view cone, enemies, teammates and treasure markers are drawn on top of the picture as they are today.
- Each room is pictured once rather than every frame, so it shouldn't slow the game down.
- The minimap and the full map both use it.
- It follows Room Map's rules: it stays hidden during "find your way back" events, and only rooms you or your teammates have explored are shown.

### Room Map changes it needs

- A way for another mod to supply the floor picture Room Map draws. Without the top-down mod installed, Room Map keeps its current plain map.
