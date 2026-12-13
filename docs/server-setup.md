# Setting up a server

XUI is in pre-release and isn't on a mod page yet. Download `XUI.hfmod` from the [releases page](https://github.com/Ryannlt/XUI/releases) and load it straight from disk. This takes a few lines in your server config, and every player needs the same file.

Settings, Appearance shows which version you have. On the server, `rc xui` answers with it.

## 1. Add XUI to the server config

Put `XUI.hfmod` somewhere on the server's PC. Add one line for it at the top of the config, and one in every rotation:

```text
mods_installed_local 4000000001 D:\Mods\XUI.hfmod

!map_rotation start
map_name PalisadeArena
game_mode ArmyBattlefield
load_mod 4000000001
!map_rotation end
```

The number is an id you pick. It has to be a number, each mod needs its own, and `load_mod` uses the same one.

## 2. Join with the same file

Start the game with the server's address and one `-mods_installed_local` option per mod. Use the same ids as the server config and the path on your own PC:

```text
"Holdfast NaW.exe" "-serveraddress=127.0.0.1" "-serverport=20100" "-mods_installed_local=4000000001=D:\Mods\XUI.hfmod"
```

The game keeps a copy of each mod as `Holdfast NaW_Data\Modifications\<id>.hfmod` and loads that copy first. After you update a mod, replace that file too, with the game closed.

## 3. Make yourself a superadmin

1. Start the server once. XUI makes an `XUI` folder beside the server for its files.
2. Add your Steam id to the server's admins file and restart the server.
3. Join and run `rc admin superadmin file <path>`. Use the same path the server starts with in `-serverAdminsFilePath`.

XUI remembers the path. You can now add more superadmins from the Groups tab.

## 4. Point XUI at your config

Add this line at the top of the server config, with your config's name:

```text
mod_variable XUI:LogsHostConfig:MeleeTraining
```

The Maps tab reads your rotations from that config, and the Logs tab finds the game's log files with it.

XUI tries the name as you wrote it, then with `.txt` on the end, then as `serverconfig_<name>.txt`. It looks beside the server, in `holdfastnaw-dedicated` and in `configs`.

## 5. Add your staff

Open the Groups tab. XUI has already made a `moderator` and an `admin` group. Pick one and press Add to put someone in it. [Groups and ranks](groups.md) explains what each group can do and how to make your own.

## Example config

XUI and a mod that joins it:

```text
mods_installed_local 4000000001 D:\Mods\XUI.hfmod
mods_installed_local 4000000002 D:\Mods\XUI Example.hfmod
mod_variable XUI:LogsHostConfig:MeleeTraining
mod_variable XUIExample:text:Welcome, {name}.

!map_rotation start
map_name PalisadeArena
game_mode ArmyBattlefield
load_mod 4000000001
load_mod 4000000002
mod_variable_local XUI:EnableDebugLogging:true
!map_rotation end
```

## Config lines

| Line | Value | Does |
| --- | --- | --- |
| `XUI:LogsHostConfig` | Your config's name | Shows your rotations in Maps and finds the game's logs. It wins over the name in Logs > Setup. |
| `XUI:EnableDebugLogging` | `true` or `false` | Writes more of what XUI does in the server log. `rc set XuiDebugLogging true` does the same while the server runs. |

Write `mod_variable` in front of a line to use it on every map. Write `mod_variable_local` inside a rotation to use it on that map only. A `#` ends the line, so write `\#` when you want one in a text.

## XUI's files

They are all in the `XUI` folder beside the server.

| File | What's in it |
| --- | --- |
| `groups.cfg` | Your groups and what each can do |
| `members.cfg` | Who is in which group |
| `server.cfg` | Where the admins file is |
| `bans.cfg` | Bans, mutes, warnings and the ban rules |
| `record.cfg` | What admins did to players in the last 90 days |
| `logs.cfg` | What you set in Logs > Setup |
| `logs/<yyyy-MM-dd>.log` | One log per day, kept for 30 days. Change that with Keep day files in Logs > Setup. 0 keeps them all. |

Change things in the panel or with `rc admin` while the server runs. Edit the files by hand only while it is off. XUI saves a `.bak` of a file before it writes to it.

## When something goes wrong

| You see | Do this |
| --- | --- |
| No `XUI` folder | XUI wasn't allowed to make one. Look for `XUI-groups.cfg` and the others beside the server. |
| A change is refused because a file can't be read | Another program has the file open. Close it and change the map. |
| The Maps tab has no rotations | Check the name in `XUI:LogsHostConfig`. |
| You can't see the Groups tab | Your Steam id isn't in the admins file, or the server hasn't restarted since you added it. |
