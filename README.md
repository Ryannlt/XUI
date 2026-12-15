# XUI

*An admin panel for **Holdfast: Nations At War**. Run commands, change settings and look after your players from one window in game.*

XUI is in pre-release. Expect bugs, and expect things to change before 1.0.

Press **F5** to open it. On a gamepad, hold d-pad down for half a second.

Everyone on the server can open the panel. What they see in it depends on their rank. A regular player gets the player list and the options for how their own panel looks.

## The tabs

| Tab | What you do there |
| --- | --- |
| Commands | Run the game's admin commands from forms. Other mods put theirs here too. |
| Settings | Change the server's settings, a mod's settings, or how your panel looks. |
| Players | Find someone and teleport, revive, slay, mute, warn, kick or ban them. |
| Maps | See your rotations, pick what plays next, or load any map. |
| Groups | Make groups for your staff and choose what each one can do. |
| Bans | Look through bans, mutes, warnings and everything your admins did to players. |
| Logs | Read kills, damage, chat, joins and admin commands. |

## Setting up

1. Download `XUI.hfmod` from the [releases page](https://github.com/Ryannlt/XUI/releases), put it on your server and start the server once.
2. Add your Steam id to the server's admins file.
3. Join, and tell XUI where that file is with `rc admin superadmin file <path>`. You only do this once.
4. Open the Groups tab and add your staff.

[Setting up a server](docs/server-setup.md) goes through each step and shows the config lines.

## Guides

* [Using XUI](docs/using-xui.md)
* [Setting up a server](docs/server-setup.md)
* [Groups and ranks](docs/groups.md)
* [Commands](docs/commands.md)

Making a mod? [Adding your mod to XUI](docs/modding.md) shows how to get your commands and settings into the panel, and there is an [example mod](https://github.com/Ryannlt/XUIExample) to copy from. The [protocol](XUI-PROTOCOL.md) has every detail. [AGENTS.md](https://github.com/Ryannlt/XUIExample/blob/main/AGENTS.md) is for coding agents.

## Support

Found a bug or have an idea? Open an issue on GitHub or message **@ryanlt** on Discord.

## License

XUI is under the [GNU General Public License v3.0](LICENSE) with a few [exceptions](LICENSE-EXCEPTIONS.md). You can use it, change it and share it. If you share a changed version, keep the credit and share its source under the same license.

Your own mod can work with XUI under any license, closed source included. The example mod and the files you copy from it are MIT.

The fonts XUI comes with have [their own licenses](Fonts/NOTICE.md).
