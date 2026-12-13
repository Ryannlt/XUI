# Joining a mod to XUI, for coding agents

XUI is an admin panel for Holdfast: Nations At War. This file tells you how to add a mod's commands and settings to it. It
works on its own. The mod you are working in needs nothing else from you but the two folders named below.

Every C# sample here is copied from the example mod next to this file.

## What you are working with

- The mod is a C# script mod for HBox, Holdfast's Unity project. It lives in `Assets/Mods/<Mod>`.
- The same code runs on the server and on every client. Joining XUI happens on the server only. You write no UI code.
- Mods can't reference each other's code. Each mod carries its own copy of the two folders, under its own namespace.
- The game refuses a mod that uses `System.IO`, `System.Reflection`, `System.Environment` or `System.Diagnostics.Process`.
- The game loads the mod again on every map change, so anything kept in a field is gone after the map.

## 1. Pick where it goes

| The mod has | Use |
| --- | --- |
| Commands, settings or both | `Command`, `Switch`, `Number`, `Text`. They show in XUI's Commands tab and in Settings, under Mods |
| A table, live state, or things a player builds | `Tab`, for a tab of its own. Its buttons still run commands you declare |

Start without a tab. Ask the modder before you add one.

## 2. Copy two folders

1. Copy `XUIExample/Shared/Panel/Protocol` and `XUIExample/Shared/Panel/Join` into the mod, beside its own scripts.
2. In the copied files only, replace `XUIExample.` with the mod's own namespace and a dot.
3. Don't edit them otherwise. Updating means replacing both folders and doing step 2 again.
4. Copy `LICENSE` in beside them, as `Shared/Panel/LICENSE`. It is the MIT License for the files you copied and has to
   stay with them. The rest of the mod can have any license.

### Starting a new mod

Copy this whole folder into `Assets/Mods`, name it after the mod without the `~`, and do step 4. Then:

1. Rename the `XUIExample` folder inside it and `XUIExampleMod.cs`, and replace `XUIExample` in every `.cs` file.
2. In `mod.asset`, set `modName` and `author`. The name there is `XUI Example`, with a space.
3. Write the mod's own commands and settings, then delete `Features/Greeter`, `Features/Showcase` and their lines in the mod
   class. Keep `Shared/Players/PlayerBook.cs` only if you need players' names.
4. Replace `README.md` with the mod's own. Delete `AGENTS.md`, `CLAUDE.md` and the `LICENSE` at the top.

The mod needs no script scene. HBox asks for one only when a mod has a `MonoBehaviour`, and joining XUI adds none.

## 3. Make the link

```csharp
using XUIExample.Shared.Panel.Join;
using XUIExample.Shared.Panel.Protocol;
```

`Join` holds `ModuleLink`, `ModuleInfo`, `Limits` and the rest you call. `Protocol` holds what you hand over: `ModuleAccess`,
`PanelChoice`, `PanelOption` and `PanelPage`.

In the class that implements `IHoldfastMod`, on the server, as soon as the mod loads:

```csharp
if (!ModuleLink.IsServer(handles)) return;

var info = new ModuleInfo("example", "Example", "1.0") { Support = "https://github.com/Ryannlt/XUI", ConfigPrefix = "XUIExample" };
_xui = new ModuleLink(handles, info, text => Debug.Log(Tag + text));
_greeter = new GreeterFeature(_xui, _players);
```

`GreeterFeature` is the example's own class. It declares the commands and settings shown below. `_players` is its
`PlayerBook`, a list of who is on the server with their names. Copy that file only if the mod has nothing like it.

| Value | Rule |
| --- | --- |
| Key, `"example"` | One word of letters, digits, `-` or `_`. No other mod may use it, and it never changes. It is the first word of the mod's rc commands here and of its grants. `xui`, `core`, `settings` and `admin` are taken |
| Title, `"Example"` | What players see |
| Version | The mod's own |
| `Support` | Optional. Where to ask for help. Public |
| `ConfigPrefix` | Optional. The first word of the mod's `mod_variable` lines, and the key when you leave it out. If the mod already has one, use that |

Declare every command and setting before this method returns.

## 4. Forward the callbacks

`ModuleLink` hears nothing by itself. If the mod already implements one of these, add the call to it.

```csharp
public void OnUpdateElapsedTime(float time)
{
    _xui?.Tick(time);
}

public void OnPlayerDisconnected(int playerId)
{
    _xui?.OnPlayerLeft(playerId);
}

public void OnModUnloaded(ModUnloadReason reason)
{
    _xui?.Dispose();
    _xui = null;
}

public void PassConfigVariables(string[] value) => _xui?.OnConfig(value);
public void OnRCCommand(int playerId, string input, string output, bool success) => _xui?.OnRc(playerId, input);
public void OnServerModMessage(int playerId, uint modId, string messageName, byte[] data) => _xui?.OnMessage(playerId, modId, messageName, data);
public void OnServerModSyncedSessionDataChanged(uint modId, string key, byte[] value) => _xui?.OnStoreChanged(modId, key);
```

`_xui` is null on a client, so every call needs the `?`.

`OnUpdateElapsedTime` comes every frame with the seconds since the round started. For something that happens every few
minutes, keep the time it is due next and compare. The count starts over on every map.

## 5. Declare commands

```csharp
xui.Command("greet", "Greet a player", call => GreetOne(call, call.Player("player")))
    .Describe("Sends one player the greeting set in Settings, Mods.").Player("player", "Player", "Who gets the greeting.").Button("Greet");
xui.Command("mine", "Show my greeting", call => GreetOne(call, call.PlayerId))
    .Describe("Shows you the greeting new players get.").Button("Show").For(ModuleAccess.Everyone);
```

That one line gives the command its row, its form, its typed form (`rc example greet 12`), its grant (`example.greet`) and
its checks. Your method runs only after the player's right to run it and every value have been checked.

| Add | For |
| --- | --- |
| `.Describe(text)` | What it does, in a sentence or two |
| `.Player(name, label, description)` | A player, found by name, tag or id. They are on the server and the caller outranks them. Commands for everyone skip the rank. An id typed as rc can be a bot's |
| `.Number(name, label, start, limits, description)` | A number. `new Limits(0, 30)` or `new Limits(0, 10, 0.5)` |
| `.Choice(name, label, description, choices)` | One of a known list of `PanelChoice`. The first is picked at the start. Give one a `Label` when its value isn't plain words |
| `.Switch(name, label, description)` | On or off |
| `.Text(name, label, description)` | Free text. It takes the rest of the line, so it comes last. It can arrive empty, so check it |
| `.Option(new PanelOption { ... })` | Any other control: arenas, a point on the map, a color, a time |
| `.Button(label, confirm)` | The button's word. `confirm: true` asks twice |
| `.For(access)` | Who may run it. See Access |

```csharp
.Choice("mode", "Mode", "Which fights to list.", new PanelChoice { Value = "live" }, new PanelChoice { Value = "history" });
```

A command can't be named `set`. That word changes the settings.

In your method, read values with `call.Player("player")`, `call.Number("count")`, `call.Text("words")` and
`call.IsOn("loud")`. `call.PlayerId` is who ran it. Answer with `call.Reply(...)` or `call.Refuse(...)`:

```csharp
call.Refuse($"Nobody on the server has the id {playerId}.");
call.Reply($"Greeted {_players.NameOf(playerId)}.");
```

To put words on a player's screen outside an answer:

| Call | Shows |
| --- | --- |
| `_xui.Tell(playerId, text)` | A private message to one player |
| `_xui.TellAll(text)` | A message to everyone. It is one command however many play, so use it for a timer too |

Never use the game's `quietBroadcastMessage` or `quietPrivateMessage` for this. They only reach other mods, and players see
nothing.

If the mod already has rc commands, keep them. Call the same method from both places.

## 6. Declare settings

```csharp
_onSpawn = xui.Switch("onspawn", "Greet on spawn", true, "Greets each player the first time they spawn on a map.");
_text = xui.Text("text", "Greeting", "Welcome, {name}.", "What the player reads. {name} becomes their name.");
_delay = xui.Number("delay", "Delay", 3, new Limits(0, 30), "How long after the spawn the greeting shows.").Unit("s");
```

- Keep what comes back and read `IsOn`, `Number` or `Value` each time you need it. `Changed` is raised after a change.
- `rc example set delay 5` and `mod_variable XUIExample:delay:5` work with nothing more from you.
- `mod_variable` counts for every map, wherever it stands in the server config. `mod_variable_local` goes inside a rotation
  and counts for that map.
- A text in a config line may hold spaces, `:` and links. A `#` cuts the line off there, so write it as `\#`.
- A change made in XUI lasts until the map changes. The config line holds the lasting value. Don't add saving unless the
  modder asks for it.
- One grant covers all of a mod's settings: `example.set`.

## 7. Access

| Level | Who |
| --- | --- |
| `ModuleAccess.Granted` | Admins, and groups a server owner gave the command. This is the default |
| `ModuleAccess.Everyone` | Any player, from the panel. The game passes a typed rc on only for admins |
| `ModuleAccess.AdminsOnly` | Admins. No grant can open it |

An admin is on the server's admin list, or logged in with `rc login`. Members of an XUI group are not admins, even in the
group named `admin`. Anyone who has the rc password can become one, so if the modder wants something kept from moderators,
tell them that.

**Use `AdminsOnly`** for anything that shows or tells where players are, anything that can't be undone, and anything that
changes the server itself. Use `Everyone` only for what a plain player should be able to do at any moment. When you aren't
sure, leave the default and ask the modder.

## 8. A tab of its own

```csharp
xui.Tab(Pages);
```

`Pages` gets the rights of the player it builds for and returns a list of `PanelPage`. One page is one section at the top of
the tab. An empty list hides the tab.

```csharp
private List<PanelPage> Pages(PlayerRights rights) =>
    rights.IsAdmin ? new List<PanelPage> { _blocks.Build(), _options.Build(), _lists.Build(), _staged.Build() } : new List<PanelPage>();
```

- Build every page for that one player. Leave out what they may not see.
- Every `Run` and `Text` on a button is a line of a command you declared, as `example stop 2`. Add `.OnlyInTab()` to a
  command that shouldn't also show in the Commands tab.
- `xui.RowOf(command)` turns a declared command into a row for a page.
- Call `xui.Refresh()` when something the pages show has changed by itself. After a press it happens by itself.

| To draw | Read |
| --- | --- |
| Bars, tables, columns, status, facts | `XUIExample/Features/Showcase/BlocksPage.cs` |
| Every option type | `XUIExample/Features/Showcase/OptionsPage.cs` |
| Rows inside rows, add and remove | `XUIExample/Features/Showcase/ListsPage.cs` |
| Forms that wait for one Apply | `XUIExample/Features/Showcase/StagedPage.cs` |

Every block, option and key is listed in
[XUI-PROTOCOL.md](https://github.com/Ryannlt/XUI/blob/main/XUI-PROTOCOL.md). If you can't open it, use the four files above
or ask the modder for it. Don't guess a key.

## 9. Rules

1. **Never run a client's `rc` for a button.** Everything goes through the commands you declare.
2. **Never show a player where others are** unless `rights.SeesPositions` is true. In a command, that is
   `call.Rights.SeesPositions`. No setting may switch this off.
3. **Never put a player's words into a console command yourself.** The console reads `;` as a new command and runs it as the
   server. `Tell` and `TellAll` are safe. For any other command, put the words through `ModuleLink.OneLine(text)` first.
4. **Nothing private in the store or in config lines.** Every client can read `SessionDataStore` and every `mod_variable`.
5. **Don't edit the `Protocol` and `Join` folders.**
6. **Never rename a command's name or the key** once the mod is in use. Server owners' grants are kept by them. Change the
   label.
7. Player ids are reused. Forget everything about a player in `OnPlayerDisconnected`.
8. A run is at most 512 bytes. Keep texts short.

If you write the messages yourself and skip `ModuleLink`, these come on top: check the player's rights on the server for every
single run, treat every byte as hostile, and know that a switch that is on arrives as its option's bare name and one that is
off doesn't arrive at all.

## 10. Make it read well

- Labels say what a thing does in plain words: "Line distance", never `lineDist`.
- Every command and every option has a description. A player on a pad has nothing else to go by.
- Buttons start with a verb.
- `confirm: true` on whatever deletes, kicks or can't be undone.
- Say the unit with `.Unit("s")`.
- A refusal says what went wrong and what to do next.
- Send no colors and no sizes. Players pick their own theme.

## 11. Check your work

Build the mod with HBox's Script Wizard, load it on a server together with XUI, and read the server log. The server config
needs both mods, each with its own `mods_installed` line at the top and a `load_mod` line in every rotation.

| Line in the log | Means |
| --- | --- |
| `This mod's channel is 4000000001.` | The mod knows its own channel |
| `Joined XUI on channel 4000000002 as 'example'.` | It found XUI |
| `Module example joined the panel on channel 4000000001.` (from XUI) | XUI found it |
| `Player 6: 'example greet 12' ran: Greeted Hal.` | A run arrived, with what it answered. `refused` says why not |

| What you see | Cause |
| --- | --- |
| No channel line | `Tick` or `OnStoreChanged` isn't forwarded, or the link is made on a client only |
| A channel line and no join | XUI isn't loaded on this map |
| `can't join as 'example'` | Another mod has the key, or it is one of XUI's |
| Joined, and no pill | The player has no right to any of it. Try as a superadmin |
| A press does nothing and XUI says `No answer` | `OnServerModMessage` isn't forwarded |
| A typed `rc example ...` does nothing | `OnRCCommand` isn't forwarded |
| A config line is ignored | `PassConfigVariables` isn't forwarded, or the log has a line that says why |
| `needs XUI 1.0 or newer` in the tab | The server's XUI is too old |

Then tell the modder what to try in game:

- [ ] Each command runs from the Commands tab and as a typed rc.
- [ ] A wrong value is refused with words that help.
- [ ] A setting changes with Apply and goes back to the config's value on the next map.
- [ ] A player in a group with one grant sees that command and nothing else.
- [ ] A player without a group sees only what is for everyone.
