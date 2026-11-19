# XUI

*An admin panel for **Holdfast: Nations At War**. Press F5 to open it. Other mods, such as MDS, add their own tab.*

## Using the panel

* **F5** opens and closes it. Escape closes an open dropdown only.
* **Commands** runs the server's console commands with a form for each one. **Players** lists who is on, with Message, Slay, Revive and Kick.
* Pick a command in the list on the left. Its options open beside it. The bar at the bottom shows what was sent and what the server said.
* Buttons that kick, ban or restart ask twice.
* Only logged-in admins can use it for now. If the panel says it is locked, press Unlock, or log in with `rc login` first.

## Adding your mod's tab

Your server sends pages and XUI draws them. See `XUI-PROTOCOL.md`.

---

## Command Quick Reference

Prefix all commands with `rc` and run as a logged-in server admin.

```
rc admin menu
rc Xui
rc set XuiDebugLogging true
rc get XuiDebugLogging
```

---

## Commands

### `admin menu`

**Usage:** `rc admin menu`

* Sends you the panel's pages. The panel runs it for you when you press Unlock.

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

---

## Example Config

```text
mods_installed <workshop id>

!map_rotation start
map_name PalisadeArena
game_mode ArmyBattlefield
load_mod <workshop id>
mod_variable_local XUI:EnableDebugLogging:true
!map_rotation end
```

---

## Support

Feedback & bugs: open a GitHub issue or DM **@ryanlt** on Discord.
