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
<img width="320" height="320" alt="rooms" src="https://github.com/user-attachments/assets/26c8a4a6-9c3a-458a-a96b-3fac2f7f307a" />
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 300 300" width="320" height="320" role="img" aria-label="Rendered top-down view of the rooms with real floor textures and shadows" style="border-radius:8px;background:#050608;border:1px solid #2c3540">
<defs>
<pattern id="tiles" width="12" height="12" patternUnits="userSpaceOnUse"><rect width="12" height="12" fill="#5b4c3d"/><rect width="6" height="6" fill="#6a5947"/><rect x="6" y="6" width="6" height="6" fill="#6a5947"/></pattern>
<pattern id="planks" width="40" height="8" patternUnits="userSpaceOnUse"><rect width="40" height="8" fill="#6b4a2e"/><path d="M0 7.5 H40 M18 0 V8" stroke="#4e3521" stroke-width="1"/></pattern>
<pattern id="carpet" width="10" height="10" patternUnits="userSpaceOnUse"><rect width="10" height="10" fill="#4a2f52"/><circle cx="5" cy="5" r="1.4" fill="#5e3d68"/></pattern>
<pattern id="stone" width="16" height="16" patternUnits="userSpaceOnUse"><rect width="16" height="16" fill="#3e4a52"/><path d="M0 8 H16 M8 0 V8 M0 16 M4 8 V16" stroke="#2f383f" stroke-width="1"/></pattern>
<radialGradient id="lamp"><stop offset="0" stop-color="#ffd98a" stop-opacity="0.45"/><stop offset="1" stop-color="#ffd98a" stop-opacity="0"/></radialGradient>
</defs>
<rect width="300" height="300" rx="7.5" fill="#050608"/>
<rect x="20" y="110" width="120" height="80" fill="url(#carpet)"/><rect x="140" y="40" width="90" height="70" fill="url(#stone)"/><rect x="140" y="110" width="140" height="80" fill="url(#planks)"/><rect x="60" y="190" width="80" height="90" fill="url(#tiles)"/><rect x="140" y="190" width="70" height="60" fill="url(#planks)"/><rect x="210" y="190" width="70" height="90" fill="#0b0e12"/>
<g fill="none" stroke="#14181d" stroke-width="7"><path d="M20 110 H140 M20 190 H60 M20 110 V190 M140 40 H230 V110 M140 40 V110 M280 110 V190 M60 280 H140 M60 190 V280 M210 250 H140"/></g>
<g stroke="#5b4c3d" stroke-width="8"><path d="M140 140 V160 M180 110 H200 M95 190 H115 M140 205 V225 M175 190 H195"/></g>
<g><rect x="43" y="139" width="44" height="30" rx="3" fill="#000" opacity="0.4"/><rect x="40" y="135" width="44" height="30" rx="3" fill="#2f6b3f" stroke="#1d3f26" stroke-width="2"/><rect x="158" y="59" width="24" height="12" fill="#000" opacity="0.4"/><rect x="155" y="55" width="24" height="12" fill="#7a5a36"/><rect x="203" y="59" width="18" height="40" fill="#000" opacity="0.4"/><rect x="200" y="55" width="18" height="40" fill="#5c3f24"/><rect x="233" y="129" width="34" height="14" fill="#000" opacity="0.4"/><rect x="230" y="125" width="34" height="14" fill="#8a6a42"/></g>
<circle cx="205" cy="150" r="40" fill="url(#lamp)"/><path d="M80 150 L40 112 A55 55 0 0 1 120 112 Z" fill="#4dcce6" opacity="0.22"/><circle cx="190" cy="150" r="5" fill="#eb4545" stroke="#000" stroke-width="1"/><rect x="96" y="226" width="9" height="9" rx="2" fill="#ffcc38" stroke="#000" stroke-width="1"/><path d="M80 142 L86 156 L80 152 L74 156 Z" fill="#4fc7ff" stroke="#000" stroke-width="1"/>
</svg>
