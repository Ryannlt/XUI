# XUI

*An admin panel for **Holdfast: Nations At War**. Other mods add their commands, settings and tabs to it.*

| Device | Open | Close |
| --- | --- | --- |
| Keyboard | F5 | F5 or the X |
| Pad | Hold d-pad down for half a second | B, once nothing is open inside the panel |

Anyone can open the panel. What you see and can run depends on your rank.

## What's in it

| Tab | What it does |
| --- | --- |
| Commands | The server's admin commands as forms, with a player finder. Mods add theirs under Mods. |
| Settings | Server settings, mod settings, and how the panel looks for you. |
| Players | Everyone on the server by side or regiment, with actions for each. |
| Maps | Your rotations, what plays next, and every map the server can load. |
| Groups | Who may do what. Superadmins only. |
| Bans | Bans, mutes, warnings and the record of admin actions. |
| Logs | Kills, damage, chat, joins, admin use and rounds. |

## Setting up

1. Install XUI and start the server once.
2. Put your Steam id in the server's admins file. That makes you a superadmin.
3. Tell XUI where that file is, once: `rc admin superadmin file <path>`.

[Setting up a server](docs/server-setup.md) has the rest.

## Guides

| For | Read |
| --- | --- |
| Admins | [Using XUI](docs/using-xui.md), [Commands](docs/commands.md) |
| Server owners | [Setting up a server](docs/server-setup.md), [Groups and ranks](docs/groups.md) |
| Modders | [Adding your mod to XUI](docs/modding.md), the [example mod](XUIExample~/README.md), the [protocol](XUI-PROTOCOL.md) |
| Coding agents | [AGENTS.md](XUIExample~/AGENTS.md) |

## Support

Feedback & bugs: open a GitHub issue or DM **@ryanlt** on Discord.

## Fonts

XUI comes with Inter, Lato and Roboto. Their licenses are in [Fonts/NOTICE.md](Fonts/NOTICE.md).
