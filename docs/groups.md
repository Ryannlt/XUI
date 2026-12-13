# Groups and ranks

Everyone on the server has one of these ranks:

| Rank | Who | What they can do |
| --- | --- | --- |
| Superadmin | On the server's admins file | Everything. Nobody can act on them. |
| Admin | Logged in with `rc login` | Everything except the Groups tab. They can't act on a superadmin. |
| A group | Anyone you put in a group | What the group is allowed, on players below them |
| User | Everyone else | See the player list and change how their own panel looks. A mod can open more to them. |

Superadmins manage groups in the Groups tab. The same changes work with `rc admin group` and `rc admin user`, or in `groups.cfg` and `members.cfg` while the server is off.

## How a group works

| Part | What it does |
| --- | --- |
| Parent | The group can do everything its parent can. |
| Immunity | A number from 0 to 99. Members can only act on players with a lower one. |
| Grants | The commands, settings and tabs the group is allowed. |

## The groups you start with

XUI makes two groups the first time it runs. You can change them or delete them.

| Group | Can do |
| --- | --- |
| `moderator` | Warn, kick, slay, slap, revive, mute and message players, send them to their regiment, broadcast, and read the logs and chat. Their mutes last a day at most. They can't ban anyone or change settings. |
| `admin` | Every command and setting, and all of MDS and Closing Circle. They can't open the game's own log files. |

## Grants

Tick a command in the Groups tab to grant it. In a command or a file you write the grant out:

| Grant | Allows |
| --- | --- |
| `core.serverAdmin.kick` | One of the game's commands, its words joined with dots |
| `core.@Chat` | A whole category of the Commands tab |
| `settings.@Combat` | A category of Settings |
| `core.admin.ban` | One of XUI's own commands |
| `mds.xvx` | One command of a mod |
| `mds.*` | Everything a mod lets a group have |
| `*` | Everything a group may have |

Three commands can't be given to a group:

* The player list. It shows IP addresses. The Players tab has the same players without them.
* Server transfer, which asks for the senior admin password.
* Any command, which runs whatever you type.

Delayed command only queues what the group is allowed to run. A mod can keep some of its own commands for admins, and those aren't listed in the Groups tab.

## Restrictions

A restriction limits how a group uses a command. Pick the command in the Groups tab to add one.

| Rule | Limit |
| --- | --- |
| `self` | Only on themselves |
| `max <option> <number>` | At most this much. `none` lifts it |
| `only <option> <values>` | Only these values |
| `except <option> <values>` | All but these |
| `all <option>` | Lifts an `only` or `except` |

They work on the game's commands and XUI's own. Commands from other mods ignore them.

## Example: moderators

A moderator who can kick, mute and warn, and ban someone for up to a day:

```
rc admin group moderator create user 50
rc admin group moderator grant core.admin.kick
rc admin group moderator grant core.admin.mute
rc admin group moderator grant core.admin.warn
rc admin group moderator grant core.admin.ban
rc admin group moderator restrict core.admin.ban only length 10m,30m,1h,6h,1d
rc admin user add 12 moderator
```

Your server already has a `moderator` group from the first run. Skip the first line if you still have it.

## Example: casters

Someone who can use Closing Circle's stage preview and nothing else:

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

Members get a Commands tab with that one command in it.
