# Setting up a server

1. Install XUI and start the server once. XUI makes an `XUI` folder beside the server with its cfg files.
2. Put your Steam id in the server's admins file. That makes you a superadmin.
3. Tell XUI where the admins file is, once: `rc admin superadmin file <path>`. Use the path the server was started with (`-serverAdminsFilePath`).
4. Add `mod_variable XUI:LogsHostConfig:<config name>` to your server config so the Maps tab can read your rotations and Logs can find the game's log files.
5. Open Groups and put your staff in groups. The first run makes a moderator group and an admin group to start from.

[Groups and ranks](groups.md) shows how to build a group.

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

If a file is there but XUI can't read it, XUI leaves it alone. It logs a warning, and every change that would be saved in that file is refused until you free the file and change the map.

## Config lines

Use **global** `mod_variable` or **per‑map** `mod_variable_local` to set options. A global line counts for every map, wherever it stands in the file. A per‑map line only works inside a rotation. A `#` cuts a line off there, so write `\#` when you need one in a text.

**Format:** `XUI:<ConfigVariable>:<Argument(s)>`

* **EnableDebugLogging**: `true | false`
* **LogsHostConfig**: the name of the server config, as in `output_<name>.txt`. XUI then looks for the game's log files in `holdfastnaw-dedicated` and fills the empty paths in Logs Setup. It wins over Setup's Host config name.
  The Maps tab reads your rotations from the config by this name too. It tries the name as given, then with `.txt`, then `serverconfig_<name>.txt`, beside the server and in `holdfastnaw-dedicated` and `configs`.

## Example config

XUI with one mod that joins it. Every mod has a `mods_installed` line at the top and a `load_mod` line in each rotation.

```text
mods_installed <XUI's workshop id>
mods_installed <the other mod's workshop id>
mod_variable XUI:LogsHostConfig:MeleeTraining
mod_variable XUIExample:text:Welcome, {name}.

!map_rotation start
map_name PalisadeArena
game_mode ArmyBattlefield
load_mod <XUI's workshop id>
load_mod <the other mod's workshop id>
mod_variable_local XUI:EnableDebugLogging:true
!map_rotation end
```

## Debug logging

`rc set XuiDebugLogging true` turns debug lines in the server log on. They are off by default.
