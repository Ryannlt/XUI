# Adding your mod to XUI

You can put your mod's commands and settings in XUI, or give it a tab of its own. Your code runs on the server and XUI
draws the rest, so you don't write any UI.

Your mod keeps its own license. The files you copy are MIT, and XUI's GPL doesn't reach a mod that only works with it. The
[license exceptions](../LICENSE-EXCEPTIONS.md) say so in full.

If you use a coding agent, give it [AGENTS.md](https://github.com/Ryannlt/XUIExample/blob/main/AGENTS.md). It has the same steps.

## What you need

* The HBox project, with a script mod you can build.
* XUI on your test server, next to your mod.
* The [example mod](https://github.com/Ryannlt/XUIExample). It has its own repo, so you don't need XUI's source.

## Commands and settings, or a tab

| | In XUI's tabs | Your own tab |
| --- | --- | --- |
| Good for | A few commands and settings | Tables, live state, things a player builds |
| Where players find it | Commands and Settings, under Mods | A tab with your mod's name |
| Code | One line per command or setting | A page per section |

You can have both. The first one is the quickest to get working.

## Starting a new mod

1. Download the [example mod](https://github.com/Ryannlt/XUIExample), put it in `Assets/Mods` and rename the folder to your mod's name.
2. Rename the `XUIExample` folder inside it and `XUIExampleMod.cs` the same way.
3. Replace `XUIExample` with your name in every `.cs` file.
4. Set `modName` and `author` in `mod.asset`. The name there is `XUI Example`, with a space.
5. In the mod class, change the key, the title and the version:

```csharp
var info = new ModuleInfo("example", "Example", "1.0") { Support = "https://github.com/Ryannlt/XUI", ConfigPrefix = "XUIExample" };
```

6. Delete `Features/Showcase` and its line in the mod class. Keep it if you want a tab to work from.
7. Change the Greeter into your own commands and settings, or delete `Features/Greeter` once you have yours.
8. Move `LICENSE` into `Shared/Panel`. It is the MIT License for the files you copied and has to stay with them. The rest of your mod can have any license.
9. Write your own `README.md`, and delete `AGENTS.md` and `CLAUDE.md`.
10. Build, load it next to XUI and open the Commands tab. [Setting up a server](server-setup.md#example-config) has a config with two mods.

Your key is one word that no other mod uses. Server owners' grants start with it, so pick one you can keep. `xui`, `core`, `settings` and `admin` are taken.

You don't need a script scene unless your mod has a `MonoBehaviour` of its own.

## Adding XUI to a mod you have

1. Copy `XUIExample/Shared/Panel/Protocol` and `XUIExample/Shared/Panel/Join` from the example mod into yours.
2. Replace `XUIExample.` with your own namespace and a dot in those files.
3. Copy the example's `LICENSE` into your `Shared/Panel`. It is the MIT License for the files you just copied.
4. Make a `ModuleLink` when your mod loads on the server, as [XUIExampleMod.cs](https://github.com/Ryannlt/XUIExample/blob/main/XUIExample/XUIExampleMod.cs) does.
5. Forward the callbacks that file forwards. XUI hears nothing from your mod until you do.
6. Keep your own rc commands. Have them and XUI's commands call the same method.

## A command

```csharp
xui.Command("greet", "Greet a player", call => GreetOne(call, call.Player("player")))
    .Describe("Sends one player the greeting set in Settings, Mods.").Player("player", "Player", "Who gets the greeting.").Button("Greet");
```

You get:

* a row in the Commands tab with a player finder and a Greet button
* `rc example greet 12`
* the grant `example.greet` in the Groups tab
* a check of who ran it and of every value, before your method runs. A player is on the server, and a number is in its range

Answer the player from your method:

```csharp
call.Refuse($"Nobody on the server has the id {playerId}.");
call.Reply($"Greeted {_players.NameOf(playerId)}.");
```

The other options are `Number`, `Choice`, `Switch` and `Text`. `Option` takes any control XUI has. A `Text` can arrive empty, so check it.

A command can't be named `set`. That word changes your settings.

To tell players something at any other time, use `_xui.Tell(playerId, text)` for one player and `_xui.TellAll(text)` for everyone. The game's own quiet messages are for mods and show players nothing.

## A setting

```csharp
_delay = xui.Number("delay", "Delay", 3, new Limits(0, 30), "How long after the spawn the greeting shows.").Unit("s");
```

You get:

* a row in Settings, under Mods, with a slider, a box and its unit
* `rc example set delay 5`
* `mod_variable XUIExample:delay:5` in the server config

Read `_delay.Number` whenever you need it. A change made in XUI lasts until the map changes. The config line holds the value
for good, and XUI shows players the line to copy. A `#` in a config line cuts it off there, so write `\#` in a text.

## Who may use it

| Level | Who |
| --- | --- |
| `Granted` | Admins, and groups that were given it. You get this one when you say nothing |
| `Everyone` | Any player, from the panel. The game passes typed rc on only for admins |
| `AdminsOnly` | Admins. No group can be given it |

An admin is on the server's admin list or logged in with `rc login`. Members of an XUI group are not admins, even in the group named `admin`.

Set it with `.For(ModuleAccess.Everyone)`. Use `AdminsOnly` for anything that shows where players are and anything you can't
take back.

Server owners give your commands to a group in the Groups tab, where your mod has a pill with its commands. One grant,
`example.set`, covers all your settings.

## A tab

```csharp
xui.Tab(Pages);
```

`Pages` builds your pages for one player and returns them. Each page is a section at the top of your tab. Return an empty
list and that player doesn't see the tab.

The Showcase has a page for each way to build one. Load the example, find what you want on screen and open its file.

## Common mistakes

| You see | Do this |
| --- | --- |
| Nothing of your mod in XUI | Look for `Joined XUI` in the server log. Without it, check that `Tick` and `OnStoreChanged` are forwarded |
| `can't join as` in the log | Another mod has your key. Change yours |
| `No answer from` at the bottom of XUI | Forward `OnServerModMessage` |
| A pin or a grant is gone after an update | You renamed a command. Put the old name back and change the label |
| A setting is back to its old value | The map changed. Put the line in the config |
| A long Apply is refused | Keep texts short. One run is at most 512 bytes |
| A message you built ran a command | Something a player typed had a `;` in it. Send it with `Tell` or `TellAll`, or put it through `ModuleLink.OneLine` first |
| A message went out and nobody saw it | It was one of the game's quiet messages. Use `Tell` or `TellAll` |

## Updating

Replace `Protocol` and `Join` with the ones from the newest example mod and replace the namespace again. An older copy keeps working with a
newer XUI. You only need the new one for new features.

## Reference

[XUI-PROTOCOL.md](../XUI-PROTOCOL.md) lists every message, page, block and option, for writing your own pages or for joining
without the example's code.
