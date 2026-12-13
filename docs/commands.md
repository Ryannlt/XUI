# Commands

Type these in the console with `rc` in front. You need to be logged in with `rc login` or be on the server's admins file. Players in a group use the panel instead and don't have to log in.

## Quick reference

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

## Details

`<player>` is a player id, or an AGS id. Use the AGS id for someone who has left. XUI remembers players for two hours after they leave.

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
* Nobody owns the shots or blasts, so they hurt every side and nobody gets the kill. The game's own `rc combat` only works after an rc login, so XUI has these.

### `admin warn`, `kick`, `mute` and `ban`

**Usage:**
* `rc admin warn <player> <reason>`
* `rc admin kick <player> <reason>`
* `rc admin mute <player> <chat|voice|both> <length> <reason>`
* `rc admin ban <player> <length> <reason>`

* Lengths are `10m 30m 1h 6h 1d 3d 1w 30d perm`. A group can be capped with `restrict <group> core.admin.ban only length 10m,30m,1h,6h,1d`.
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
* `logfiles` reads a page of the game's own log files or one of XUI's day files. The `logfiles` grant opens them to a group. `output` and `admin` can show where players are, so give it only to people you trust with that.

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

### `set XuiDebugLogging`

**Usage:** `rc set XuiDebugLogging <true|false>`

* Turns debug lines in the server log on or off. Off by default.
