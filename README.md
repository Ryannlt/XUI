# XUI

*An admin panel for **Holdfast: Nations At War**. Press F5 to open it. Other mods, such as MDS, add their own tab.*

## Using the panel

* **F5** opens and closes it. Escape closes an open dropdown only.
* **Commands** has every server console command and every word they take, sorted the way ULX sorts them: Players, Teleport, Chat, Round, Maps, World, Bots, Bot control, Ships, Vehicles and Server. Each has a form with dropdowns for players, maps, factions, weather and the rest. **Players** lists who is on, with Message, Slay, Revive and Kick.
* A command the game adds in an update shows up under Other with a plain text box until XUI describes it.
* Pick a command in the list on the left. Its options open beside it. The bar at the bottom shows what was sent and what the server said.
* **Maps** lists the rotations from your server config with the one playing now and the next. Pick one to go to it, restart the round on it or queue it for when the round ends, with other factions if you want. **All maps** loads any map the game has, with the modes that map supports and the factions each mode allows.
* Buttons that kick, ban, change the map, restart or shut down ask twice.
* Only logged-in admins can use it for now. If the panel says it is locked, press Unlock, or log in with `rc login` first.

## Adding your mod's tab

Your server sends pages and XUI draws them. See `XUI-PROTOCOL.md`.

---

## Command Quick Reference

Prefix all commands with `rc` and run as a logged-in server admin.

```
rc admin menu
rc admin maps
rc admin maps queue 3
rc admin maps queue clear
rc Xui
rc set XuiDebugLogging true
rc get XuiDebugLogging
```

---

## Commands

### `admin menu`

**Usage:** `rc admin menu`

* Sends you the panel's pages. The panel runs it for you when you press Unlock.

### `admin maps`

**Usage:** `rc admin maps [queue <number|clear> [attacking defending]]`

* On its own it lists the rotations with the one playing and the next.
* `queue 3` plays rotation 3 when this round ends instead of the next one. XUI changes the map near the end of the results screen. Give both factions to change them for that round, as `queue 3 Privateer British`.
* `queue clear` takes the queued rotation off.
* Queue is off while `map_voting_enabled` is on.

### `Xui`

**Usage:** `rc Xui`

* Replies with the round, the map and how many players the mod is tracking.

---

## Configurables

* **XuiDebugLogging**: Turns debug lines in the server log on or off.

  * **args:** `true | false`
  * **default:** `false`

---

## Mod Config Variables

Use **global** `mod_variable` or **per‑map** `mod_variable_local` to set options in rotation configs.

**Format:** `XUI:<ConfigVariable>:<Argument(s)>`

* **EnableDebugLogging**: `true | false`
* **LogsHostConfig**: the name of the server config, as in `output_<name>.txt`. XUI then looks for the game's log files in `holdfastnaw-dedicated` and fills the empty paths in Logs Setup. It wins over Setup's Host config name.
  The Maps tab reads your rotations from the config by this name too. It tries the name as given, then with `.txt`, then `serverconfig_<name>.txt`, beside the server and in `holdfastnaw-dedicated` and `configs`.

---

## Example Config

```text
mods_installed <workshop id>

!map_rotation start
map_name PalisadeArena
game_mode ArmyBattlefield
load_mod <workshop id>
mod_variable_local XUI:EnableDebugLogging:true
mod_variable XUI:LogsHostConfig:MeleeTraining
!map_rotation end
```

---

## Support

Feedback & bugs: open a GitHub issue or DM **@ryanlt** on Discord.
