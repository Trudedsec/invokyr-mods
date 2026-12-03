# Team Upgrades

A **host only** shared upgrade mod for Invokyr. When one player buys an upgrade the whole team gets it, players who join late are caught up, and the host can view and change every character's upgrades from an in-game panel.

## Features

### Host only
Only the host needs the mod. Invokyr keeps each character's upgrades on the server and sends every change to all players, so friends can play without installing anything.

### Shared upgrades
- Buying an upgrade raises the rest of the team to the buyer's level.
- Each upgrade can be **shared** or **personal**. Upgrades are discovered at runtime, so new ones get a toggle automatically.
- Optional share chance (0–100%). If a roll fails, the next shared purchase of that upgrade catches the team up.
- Choose whether upgrades go to all 8 characters or only to characters someone is playing.

### Late join and save syncing
- When a player takes a character, it is raised to the team's highest level of every shared upgrade (with its own chance setting).
- When a save is loaded, every character is raised to the highest level anyone has.

### Host panel
Press **F8** (configurable) as the host to open a grid of characters × upgrades:

- **− / +** on any cell to change one character's level.
- **Everyone listed** row to change an upgrade for all shown characters at once.
- **Max** / **Clear** per character.
- Click an upgrade's header to switch it between shared and personal.
- Buttons to turn sharing and join sync on or off, show characters in use or all 8, and **Sync team to highest**.

Changes reach every player and are saved with the run.

## Installing

1. Install [BepInEx 6 (Unity IL2CPP)](https://builds.bepinex.dev/projects/bepinex_be) and run the game once.
2. Put `TeamUpgrades.dll` in `Invokyr/BepInEx/plugins/TeamUpgrades/`.

## Configuration

`BepInEx/config/invokyr.teamupgrades.cfg`

| Section | Setting | Default | Description |
| --- | --- | --- | --- |
| General | `Enabled` | `true` | Share bought upgrades with the team. |
| General | `ShareChance` | `100` | Chance (0–100) a purchase is shared. |
| General | `ShareWithUnusedCharacters` | `true` | Share with all 8 characters, or only those being played. |
| General | `SyncOnLoad` | `true` | Even the team out when a save is loaded. |
| Late Join | `SyncOnJoin` | `true` | Catch a character up when a player takes it. |
| Late Join | `JoinSyncChance` | `100` | Chance (0–100) for each missing level on join. |
| Host Panel | `ToggleKey` | `F8` | Key that opens the panel (Input System key name). |
| Host Panel | `OnlyCharactersInUse` | `true` | List only characters someone is playing. |
| Host Panel | `UnlockCursor` | `true` | Free the mouse while the panel is open. |
| Shared | `up_health`, `up_stamina`, ... | `true` | Per upgrade: shared or personal. |

## Notes

- Lowering a level clears that character's upgrades and adds back the levels they keep, because the game has no "remove one level" call.
- Mouse clicks on the panel also reach the game, so open it somewhere safe (lobby or shop) or with the pause menu open.
- Actions are logged to `BepInEx/LogOutput.log` with a `[TeamUpgrades]` prefix.

## Credits

- Design based on **[BetterTeamUpgrades](https://github.com/W1ll-Gale/BetterTeamUpgrades)** by **MrBytesized** (W1ll-Gale) for R.E.P.O.: host-only sharing, per-upgrade toggles, share and late-join chances. Rewritten from scratch for Invokyr. No code was copied.
- Replaces **TeamUpgrades 1.0.0**, the earlier Invokyr version (same plugin id and config keys).

### How it works and was built

- Built on **BepInEx 6 (IL2CPP)**, **Il2CppInterop** and **HarmonyX**.
- The game's upgrade system was studied with **ILSpy** in the generated interop assemblies. Each character's upgrades live in Mirror `SyncList`s on `CharacterUpgradesManager`, which the server changes and syncs to clients. That is why only the host needs the mod.
- Hooks: `SrvAddUpgradeToPlayerCharacter` (sharing), `SrvApplySave` (save sync) and `SrvOnEntityLinkedToPlayerCharacter` (join sync). All changes go through the game's own server methods.
