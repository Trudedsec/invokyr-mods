# Team Upgrades

Version 2.0.0 · [Download](https://github.com/Trudedsec/invokyr-mods/releases/latest/download/TeamUpgrades.zip) · [All mods](../README.md)

When one player buys an upgrade, the whole team gets it. Players who join late are caught up, and the host can change anyone's upgrades from an in-game panel.

Only the host needs this mod. The game keeps upgrades on the host's side and sends them to everyone, so your friends don't have to install anything.

## Features

- Buying an upgrade brings the rest of the team up to the same level.
- Each upgrade can be set to shared or personal. New upgrades the game adds get a setting automatically.
- Optional share chance. If a share roll fails, the next shared purchase of that upgrade catches the team up.
- Share with all 8 characters, or only the ones being played.
- A player who joins late gets the team's highest level of every shared upgrade.
- Loading a save evens everyone out to the highest levels.

## Host panel

Press F8 as the host to open a grid of characters and upgrades.

- `−` / `+` on a cell changes one character's level.
- The "Everyone listed" row changes an upgrade for every character shown.
- Max and Clear buttons for each character.
- Click an upgrade's name to switch it between shared and personal.
- Buttons to turn sharing and join sync on or off, list all 8 characters, or sync the team to the highest levels.

Changes reach every player and are saved with the run.

## Installing

1. Install [BepInEx 6 for Unity IL2CPP](https://builds.bepinex.dev/projects/bepinex_be) and start the game once.
2. Extract `TeamUpgrades.zip` into the Invokyr folder. The DLL goes in `BepInEx/plugins/TeamUpgrades/`.

## Settings

`BepInEx/config/invokyr.teamupgrades.cfg`

| Section | Setting | Default | What it does |
| --- | --- | --- | --- |
| General | `Enabled` | `true` | Share bought upgrades with the team. |
| General | `ShareChance` | `100` | Chance (0–100) that a purchase is shared. |
| General | `ShareWithUnusedCharacters` | `true` | Share with all 8 characters, or only those being played. |
| General | `SyncOnLoad` | `true` | Even the team out when a save is loaded. |
| Late Join | `SyncOnJoin` | `true` | Catch a character up when a player takes it. |
| Late Join | `JoinSyncChance` | `100` | Chance (0–100) for each missing level on join. |
| Host Panel | `ToggleKey` | `F8` | Key that opens the panel. |
| Host Panel | `OnlyCharactersInUse` | `true` | Only list characters someone is playing. |
| Host Panel | `UnlockCursor` | `true` | Free the mouse while the panel is open. |
| Shared | `up_health`, `up_stamina`, ... | `true` | Shared or personal, per upgrade. |

## Good to know

- Lowering a level clears that character's upgrades and adds back the ones they keep. The game has no way to remove a single level.
- Clicks on the panel also reach the game, so open it somewhere safe, like the lobby or shop, or with the pause menu up.
- Everything the mod does is logged to `BepInEx/LogOutput.log` with a `[TeamUpgrades]` tag.
- 2.0.0 replaces the earlier Team Upgrades 1.0.0 for Invokyr. Same plugin id and settings, so your old config still works.

## Credits

Based on the idea of [BetterTeamUpgrades](https://github.com/W1ll-Gale/BetterTeamUpgrades) by MrBytesized, a R.E.P.O. mod. Written for Invokyr from scratch.
