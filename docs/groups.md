# Groups and ranks

| Rank | Who | What they get |
| --- | --- | --- |
| Superadmin | On the server's admin list | Everything, always. Nobody below can act on them. |
| Admin | Logged in with `rc login` but not on the list | Every tab but Groups. Can't act on a superadmin. |
| Groups | Players you put in a group | The commands and tabs the group is granted, on players below them |
| User | Everyone else | The player list with no commands, how the panel looks for them, and what a mod opens to everyone |

A group has a parent, an immunity from 0 to 99 and a list of grants.

* **Parent:** the group gets everything its parent has.
* **Immunity:** members can act only on players with a lower one.
* **Grants:** what the group may run and see.

Superadmins edit all of it in the Groups tab, with `rc admin group` and `rc admin user`, or in `groups.cfg` and `members.cfg`.

## The groups you start with

XUI makes two groups the first time it runs. Change or delete them as you like.

| Group | May |
| --- | --- |
| `moderator` | Warn, kick, slay, slap, revive, mute and message players, send them to their regiment, broadcast, and read the logs and chat. Mutes last a day at most. No bans and no settings |
| `admin` | Every command and setting, and all of MDS and Closing Circle. Not the game's own log files |

## Grants

| Grant | Gives |
| --- | --- |
| `core.serverAdmin.kick` | One of the game's commands, its words joined with dots |
| `core.@Chat` | A whole category of the Commands tab |
| `settings.@Combat` | A category of Settings |
| `core.admin.ban` | One of XUI's own commands |
| `mds.xvx` | One command of a mod |
| `mds.*` | Everything a mod lets a group have |
| `*` | Everything a group may have |

Three commands stay with admins, and no grant opens them: the player list, which shows IP addresses, Server transfer,
which takes the senior password, and Any command. A group with Delayed command can only queue what it may run. Mods can keep
commands of theirs to admins the same way. Those don't show in the Groups tab.

## Restrictions

A restriction narrows a grant.

| Rule | Does |
| --- | --- |
| `self` | Only on themselves |
| `max <option> <number>` | At most this much. `none` lifts it |
| `only <option> <values>` | Only these values |
| `except <option> <values>` | All but these |
| `all <option>` | Lifts an `only` or `except` |

Restrictions work on the game's commands and XUI's own. Mods' commands ignore them.

## Example: moderators

Kick, mute and warn, and bans of a day at most, which the moderator group doesn't start with:

```
rc admin group moderator create user 50
rc admin group moderator grant core.admin.kick
rc admin group moderator grant core.admin.mute
rc admin group moderator grant core.admin.warn
rc admin group moderator grant core.admin.ban
rc admin group moderator restrict core.admin.ban only length 10m,30m,1h,6h,1d
rc admin user add 12 moderator
```

Your server already has a moderator group from the first run, so you may only have to change it.

## Example: casters

Closing Circle's stage preview and nothing else:

```
rc admin group caster create user 5
rc admin group caster grant circle.caster
rc admin user add 12 caster
```

## Example: one command of a small mod

```
rc admin group greeter create user 1
rc admin group greeter grant example.greet
```

Its members get a Commands tab with that one command in it.
