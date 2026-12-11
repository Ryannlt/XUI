# XUI

*An admin panel for **Holdfast: Nations At War**. Other mods, such as MDS, add their own tab.*

## Opening the panel

| Device | Open | Close |
| --- | --- | --- |
| Keyboard | F5 | F5 or the X |
| Pad | Hold d-pad down for half a second | B, once nothing is open inside the panel |

Anyone can open the panel. What you see and can run depends on your rank.

| Rank | Who | What they get |
| --- | --- | --- |
| Superadmin | On the server's admin list | Everything, always. Nobody below can act on them. |
| Admin | Logged in with `rc login` but not on the list | Every tab but Groups. Can't act on a superadmin. |
| Groups | Players you put in a group | The commands and tabs the group is granted, on players below them |
| User | Everyone else | Nothing until a group grants it |

## Tabs

| Tab | What it does |
| --- | --- |
| Commands | The server console commands an admin uses, sorted into Players, Weapons, Teleport, Fun, Chat, Round, World, Bots, Ships, Horses and Server. Each has a form with dropdowns, steppers, switches and a Find a player field; only messages, reasons and names are typed. Commands the Maps, Settings, Bans and Logs tabs run don't show here, and developer commands are left out (Any command still runs them). A command the game adds in an update shows up under Other with a plain text box. |
| Settings | Two sections. Server has the game's server variables in 11 categories. Changes wait until Apply. Persistent keeps them until a restart. This rotation only puts them back at the next map. A config line always wins at the next map load. Appearance is open to every player and changes only your own panel: theme, accent, custom colors, text size, fonts, compact mode and where the window opens. It applies at once and is saved on your PC. |
| Players | Everyone on the server by side or by regiment, with search. Pick a row for its actions: teleport, revive, slay, mute, message, warn, kick, ban and All commands. |
| Maps | The rotations from your server config, the next one, and every map the server can load with its modes and factions. Go to a rotation, restart it, queue it for when the round ends, or load any map. |
| Groups | Superadmins only. Groups, their parent, immunity, grants and restrictions, and who is in each. |
| Bans | XUI's bans, mutes, warnings and the record of admin actions. Timed bans kick on join. Permanent bans also go in the game's ban list. Rules sets the warning steps and the ban list file. |
| Logs | Kills, damage, chat, joins, admin use and rounds, kept for the last rounds and in day files. Server files shows the game's own log files with IPs masked. Setup is superadmin only. |

* Pick an entry in a list on the left. Its options open beside it.
* The bar at the bottom shows what was sent and what the server said. Green means it ran. Red means it was refused, with the reason.
* Buttons that kick, ban, change the map, restart or shut down ask twice.
* Stars pin favorites in Commands and Settings. Each player keeps their own.
* A player who isn't an admin still opens the panel on Settings. Server shows how to unlock it, and Appearance is theirs.

## Pad controls

| Button | Does |
| --- | --- |
| D-pad or left stick | Moves. Left and right change a slider, stepper or dropdown. |
| A or Cross | Selects, opens a dropdown, or opens the pad keyboard on a field |
| B or Circle | Closes a list or the keyboard, steps back, folds a group, then closes the panel |
| LB and RB | Top tabs |
| LT and RT | The sections at the top of a tab: Logs, Bans, Players, Maps and a module's pages |
| Y or Triangle | The tab's search field |
| X or Square | Pins the selected row as a favorite |
| Right stick | Scrolls |

The hints at the bottom name what each press does on the selected control.

## Setting up a server

1. Install XUI and start the server once. XUI makes an `XUI` folder beside the server with its cfg files.
2. Put your Steam id in the server's admins file. That makes you a superadmin.
3. Tell XUI where the admins file is, once: `rc admin superadmin file <path>`. Use the path the server was started with (`-serverAdminsFilePath`).
4. Add `mod_variable XUI:LogsHostConfig:<config name>` to your server config so the Maps tab can read your rotations and Logs can find the game's log files.
5. Open Groups and put your staff in groups. The first run makes a moderator group and an admin group to start from.

## Files

Everything sits in the `XUI` folder beside the server. Edit the files by hand while the server is down, or use the panel and `rc admin` while it runs. XUI keeps a `.bak` of each file before it saves.

| File | Holds |
| --- | --- |
| `groups.cfg` | `group <name> <parent> <immunity>`, `grant <group> <access>` and `restrict` lines |
| `members.cfg` | `member <AGS id> <group> # name` |
| `server.cfg` | `adminsfile <path>` |
| `bans.cfg` | Bans, mutes and warnings, and the ban rules |
| `record.cfg` | Admin actions on players, kept 90 days |
| `logs.cfg` | The Logs tab's Setup |
| `logs/<yyyy-MM-dd>.log` | XUI's day files. Kept 30 days by default. Set Keep day files in Logs Setup, and 0 keeps them all. |

If XUI can't make the folder, it writes `XUI-groups.cfg` and the rest beside the server, then falls back to the server's PlayerPrefs.

## Adding your mod's tab

Your server sends pages and XUI draws them. See `XUI-PROTOCOL.md`.

---

## Command Quick Reference

Prefix all commands with `rc`. A player in a group can run the words their group is granted from the panel without logging in.

```
rc admin menu
rc admin group list
rc admin group moderator grant core.serverAdmin.kick
rc admin user add 12 moderator
rc admin superadmin add 12
rc admin superadmin file C:/Server/serverAdmins.txt
rc admin toregiment 12
rc admin return 12
rc admin warn 12 Spawn camping
rc admin kick 12 Teamkilling
rc admin mute 12 chat 1h Spam
rc admin ban 12 1d Teamkilling
rc admin unban 0123456789abcdef
rc admin bans
rc admin record 12
rc admin logs
rc admin chatlog
rc admin logfiles chat 2
rc admin set keep allowPreviewAnimations true
rc admin maps
rc admin maps queue 3
rc Xui
rc set XuiDebugLogging true
```

---

## Commands

A player is a player id while they are on, or an AGS id. An AGS id also finds someone who left in the last two hours.

### `admin menu`

**Usage:** `rc admin menu`

* Sends you the panel's pages. The panel runs it when it opens.

### `admin group`

**Usage:** `rc admin group list | rc admin group <name> <create [parent] [immunity] | set <parent> <immunity> | rename <new> | delete | grant <access> | revoke <access> | restrict <access> <rule>>`

* Superadmins only.
* Access is `core.<command words>` as `core.serverAdmin.kick`, `core.@<Category>` for a whole Commands category, `settings.@<Category>`, `<module>.<command>` as `mds.xvx`, or `*`.
* Restrict rules are `self`, `max <option> <number|none>`, `only <option> <values>`, `except <option> <values>` and `all <option>`.

### `admin user`

**Usage:** `rc admin user list | add <player id> <group> | set <AGS id> <group> | remove <AGS id>`

* Superadmins only. Puts a player in a group or takes them out.

### `admin superadmin`

**Usage:** `rc admin superadmin add <player id> | file <path>`

* Superadmins only. `add` writes the player's Steam id into the admins file and has the game read it again.
* Taking someone off the list means editing the admins file on the server.

### `admin toregiment` and `admin return`

**Usage:** `rc admin toregiment <player id|me>` and `rc admin return <player id|me>`

* `toregiment` sends a player beside a living member of their regiment, or of their side.
* `return` puts a player back where they stood before XUI last teleported them.

### `admin strike`, `explode` and `hit`

**Usage:** `rc admin strike <ammo> <player id|me> [count] [spread] [sky|above|me] [launcher] [controlled]`, `rc admin explode <explosion> <player id|me> [count] [spread]` and `rc admin hit <player id|me> <damage type> <amount|kill> [head]`

* `strike` fires real shells at a player, up to 200, scattered over the spread in meters. They start in the sky, just above, or in front of you. A launcher makes them fly that gun's arc and `controlled` lands each rocket on its point.
* `explode` sets off up to 20 blasts at a player.
* `hit` deals one hit of a damage type, or kills with `kill`. `head` counts it as a headshot.
* Nobody owns the shots or blasts, so they hurt every side and nobody gets the kill. The game's own `rc combat` only works after an rc login, so XUI runs these instead.

### `admin warn`, `kick`, `mute` and `ban`

**Usage:**
* `rc admin warn <player> <reason>`
* `rc admin kick <player> <reason>`
* `rc admin mute <player> <chat|voice|both> <length> <reason>`
* `rc admin ban <player> <length> <reason>`

* Lengths are `10m 30m 1h 6h 1d 3d 1w 30d perm`. A group can be capped with `restrict <group> core.admin.ban max length 1d`.
* The player sees the reason. Warnings kick or ban on their own at the steps set in Bans > Rules. A step at 0 never acts.

### `admin unban`, `unmute` and `unwarn`

**Usage:** `rc admin unban <AGS id>`, `rc admin unmute <AGS id> [chat|voice|both]`, `rc admin unwarn <AGS id> <number>`

* You can lift what you gave, or what a lower rank gave. A line only in the game's ban list needs a superadmin.
* `unwarn` counts from 1, the oldest warning.

### `admin bans` and `admin record`

**Usage:** `rc admin bans [set <rule> <value>]` and `rc admin record <player>`

* `bans` lists the bans and mutes in force. `bans set` changes a ban rule and is superadmin only.
* `record` shows the last 10 admin actions on a player.

### `admin logs`, `chatlog` and `logfiles`

**Usage:**
* `rc admin logs [view <mode> [now|round id|today|yyyy-MM-dd] | set <rule> <value>]`
* `rc admin chatlog`
* `rc admin logfiles <output|chat|admin|players|scoreboard|yyyy-MM-dd> [page]`

* `logs` lists this round's last kills. `chatlog` lists its last chat lines.
* `logs set` changes Setup and is superadmin only. The rules include `rounds`, `damage`, `keepdays` and `hostconfig`.
* `logfiles` reads a page of the game's own log files or one of XUI's day files.

### `admin set`

**Usage:** `rc admin set <rotation|keep> <name> <value> [<name> <value> ...]`

* What the Settings tab's Apply sends. `keep` lasts until a restart. `rotation` goes back at the next map.
* Each change is checked against your group's Settings grants first. One refused change stops them all.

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
