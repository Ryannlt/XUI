# XUI protocol, version 2.0

How a mod adds its own tab to XUI's admin panel. Your mod needs no client code: XUI draws the tab from the pages your
server sends. Copy `Xui/Shared/Panel/Protocol` into your mod (change the namespace), or write the same messages yourself.

## Finding each other

No API gives a mod its own id or lists the loaded mods, so the server halves meet in the server's scene.

1. **Learn your own id.** Write any value to your own synced store from your first tick after load (a write inside
   `OnModLoaded` is never echoed to the server). `OnServerModSyncedSessionDataChanged` then fires with your id as
   `modId`. Write a new value each try: an identical value isn't replicated, so it isn't echoed.
2. **Announce yourself.** Under a root GameObject named `AdminPanel.Registry` (make it if it's missing), add a child
   named `module <key> <your id> v2.0`. `<key>` is your mod's short name, lowercase, one word. Remove it on unload.
3. **Find XUI.** Look for a child named `host <id> v2.0` once a second until you find it, then call
   `RegisterModMessageListener(<that id>)`.
4. **Tell your clients** by writing `Panel.Host` to your store: XUI's id, or `none` if it never turns up. A client that
   reads `none` may show its own panel instead.

XUI writes `Panel.Modules` to its own store (`key=id` lines) so its clients listen on your channel.

## Messages

Every message goes on its sender's own channel.

| Name | From | Payload | Your server does |
| --- | --- | --- | --- |
| `Panel.Hello` | XUI's client, on XUI's channel | XUI's version, `2.0` (a v1 XUI sends `1`) | Sends that player every page of your tab |
| `Panel.Bye` | XUI's client, on XUI's channel | nothing | Stops pushing pages to that player |
| `Panel.Run` | XUI's client, on XUI's channel | `<key>\n<seq>\n<command>` | Ignores it unless `<key>` is yours; runs the command; sends `Panel.Reply` |
| `Panel.Page` | your server, on your channel, to one player | one page as JSON | |
| `Panel.PagePart` | your server, on your channel, to one player | `<index>\n<count>\n<text>` | |
| `Panel.Reply` | your server, on your channel, to one player | `<seq>\nok\n<text>` or `<seq>\nrefused\n<text>` | |

- **Run text is hostile input.** It's what an admin would type after `rc`, at most 512 bytes, no control characters.
  Several lines of a staged Apply come joined with `;`. Run it through the same permission check as your rc commands.
- **Send one message per action.** The server drops bursts over its per-player rate cap.
- **A page over 60,000 bytes of UTF-8 goes in parts.** The game refuses a message over 64 KB, so `PanelWire.PageMessages` splits the JSON into `Panel.PagePart` messages numbered from 0, sent in order, and XUI joins them once the last one arrives. Send each message it returns and log any send that returns false.
- **Pages are per player.** Never put a page in the synced store: everything there reaches every client.
- **A player who may not use your tab** gets one page with `"denied": true`. XUI hides the tab.
- **Positions:** XUI keeps teleports and the lists that show positions for superadmins (the server's admin list or an
  rc login), and no group grant unlocks them. A module decides for its own tab; a workshop mod runs because the server
  chose it, so it may use the game's minimap data.

## Versions

`Compat.cs` in the drop-in folder holds these rules.
- **The version is `major.minor`.** Every page writes `"v"` (the major) and `"rev"` (the minor). A page with no `"v"` is
  version 1.
- **The minor goes up** for a key or block an older XUI can skip and still draw everything else. Each new key's row
  below names what an older XUI draws instead.
- **The major goes up** for a change an older XUI would draw wrong.
- **XUI reads its own major and the one before it.** A page from a newer major draws one line instead: "This tab needs
  a newer XUI (v3). This server has v2."
- **Read the Hello.** Send blocks only when `Compat.ReadsBlocks(hello)` is true, and a list page otherwise, so a v1 XUI
  still shows your tab.
- **Keep your copy in step.** `D:\Holdfast\Tools\Xui\check_protocol_copies.py` compares each module's `Protocol`
  folder with XUI's and, with `--write`, brings it in line.

## Groups

Players run commands from the panel without an rc login when an XUI group allows it. XUI keeps its server data in an
`XUI` folder beside the dedicated server, one cfg per kind: `groups.cfg` (groups and grants), `members.cfg` (AGS ids)
and `server.cfg` (settings such as `adminsfile`). If the folder can't be made, the files sit beside the server as
`XUI-groups.cfg` and so on; if files can't be written at all, they go to server PlayerPrefs as `XUI.groups.cfg` and so
on. One line each, and any line reads from any of the files:

```
group moderator user 50
grant moderator mds.xvx
member <AGS id> moderator # Hal
```

- **Grants** read `<module>.<command>`, `<module>.*` or `*`. Use your module key, as `mds`.
- **Your command list:** write your rc command names, one per line, to your own store under `Panel.Commands` once you
  have joined XUI. The Groups tab lists them under a pill named after your module, so a group can be given one at a
  time. Names only, since the store reaches every client.
- **Restrictions** (`restrict <group> <access> self | max <option> <n> | only <option> <values> | except <option>
  <values>`) are checked by XUI for vanilla commands only. A module may ignore them.
- **Immunity:** a member may only act on players whose group has a lower immunity, and never on a superadmin.
- **Superadmins** have everything and are never in the file.
- **Following changes:** XUI writes `Panel.AccessVersion` to its own store after every change. Read the cfg after load
  and again whenever that value changes (read it with `TryGetValue(hostId, key)`, since a server isn't known to hear
  another mod's store writes).
- **The drop-in evaluator** is MDS's `Shared/Access` and `Shared/Storage` folders: copy them, call
  `AccessGate.MayRun(playerId, "<module>.<command>")` in your router, and `MayRunAny(playerId, "<module>.")` to
  decide whether your tab is denied. A module that ignores groups stays admins-only, which is always allowed.

## A page

```json
{ "v": 1, "module": "mds", "tab": "MDS", "icon": "M", "order": 10,
  "page": "Drills", "pageIndex": 0, "pageCount": 5, "denied": false,
  "empty": "No drills to run.", "staged": false,
  "status": { "text": "Running pits", "action": { "label": "Stop", "text": "program stop", "confirm": false } },
  "groups": [ { "name": "Lines", "entries": [ ... ] } ],
  "arenas": [ { "n": 1, "color": "#FF0000" } ],
  "players": [ { "id": 4, "name": "Bot 2", "tag": "45e", "faction": "British", "playerClass": "Officer" } ] }
```

- A tab with `pageCount` above 1 shows its pages as the tab's sections, in the mode bar at the top, and L2 and R2 step through them on a pad. Send each page as its own message.
- `layout: "blocks"` draws the page from its `blocks` (see Blocks), and a module may use it from v2. Any other layout
  (`groups`, `players`, `bans`, `logs`, `maps`, `settings`) is one of XUI's own tabs, drawn from `data`; a module
  leaves `data` out.
- `staged: true` holds the page's changes until the player presses Apply.

**Entry:** `label`, `meta` (short text on the right), `help`, then either `command` (options appended) or `template`
(`{name}` placeholders; a word or comma part whose placeholder is empty drops out), `run` (the button's name),
`confirm` (asks twice), `secondary` (`label` and `text`, a prefix such as `preview`), `more` and `actions` (buttons with
`label`, `text`, `confirm`), `lines` (shown under the help), `options`. An entry with no `command`, `template` or
`actions` only informs and gets no button.

**Option:** `name` (the rc word), `label`, `description`, `type`, `value`, and by type:

| Type | Control | Fields |
| --- | --- | --- |
| `number` | Box plus slider, or a stepper for whole counts spanning 20 or less; with no `max`, a typed box kept between `min` and `hardMax`; with `typed: true`, a slider from `min` to `max` and a box beside it up to `hardMax` | `min`, `max`, `hardMax`, `step`, `typed` |
| `set` | Dropdown | `values`: `value`, `label`, `description` |
| `arena`, `arenas` | Dropdown, or one toggle per arena | the page's `arenas` |
| `player` | Find a player field: matches drop down as you type | the page's `players`, found by name, `tag` or id |
| `point` | Two boxes; both empty means where the player stands | |
| `flag` | Switch; on adds the option's name | |
| `name` | Dropdown, or a text field with `free: true` | `values`, `free` |
| `text` | Text field | `placeholder` |

A choice without `label` shows its `value`. Every key is optional apart from a page's `module` and `tab`, an entry's
`label`, an option's `name` and `type`, and a choice's `value`: a missing text is empty, a missing switch false and a
missing list empty, so the drop-in codec leaves those out.

`setting` and `settingValue` show an empty option's fallback as "Default: ...". `positional: true` appends the value
bare in order, `word: true` appends it bare, otherwise it goes in as `name=value`. Unknown keys are ignored, so a newer
page still loads in an older XUI.

**Shared options:** rows built from one template often repeat the same options, with only their values different.
A page may list such an option once in `shared`, as an option without `value`. A row then sends
`{ "use": 3, "value": "15" }`, which XUI reads as a copy of `shared[3]` with that value. The drop-in codec does this
on its own for any option written twice on a page, so a module never builds `shared` by hand. An XUI older than this
reads such a row as an empty option, and a choice without `label` as a blank row, so ship the module with a matching XUI.

## Blocks (v2)

A page with `"layout": "blocks"` is drawn from its `blocks`, top to bottom, with the same elements as XUI's own tabs,
so your tab looks and works like theirs with no client code. Every press sends its `run` text as a `Panel.Run`; answer
it as you would any run, then send the page again with the change. XUI keeps only a table's filter text, its folded
sections, scroll and confirm arming on the client.

Blocks take the player's own look (Settings > Appearance: theme, accent, text size, compact mode) for free. Send no
colors or sizes for XUI's own parts; a swatch or arena color is the only color a page carries.

```json
{ "v": 2, "rev": 0, "module": "mds", "tab": "MDS", "page": "Fights", "layout": "blocks",
  "blocks": [
    { "type": "bar", "items": [
      { "type": "segments", "items": [ { "label": "Live", "run": "mds view live", "on": true },
                                       { "label": "History", "run": "mds view history" } ] },
      { "type": "search", "id": "fights", "placeholder": "Filter fights, Enter" },
      { "type": "spacer" },
      { "type": "button", "label": "Clear all", "run": "mds clear", "confirm": true } ] },
    { "type": "columns", "items": [
      { "type": "column", "width": 300, "rail": true, "items": [ { "type": "facts", "items": [ { "label": "Mode", "text": "Live" } ] } ] },
      { "type": "column", "items": [
        { "type": "table", "id": "fights",
          "columns": [ { "label": "Arena", "width": 70 }, { "label": "Players", "weight": 1 } ],
          "items": [ { "type": "section", "label": "Arena 1", "swatch": "#FF0000", "items": [
            { "type": "row", "items": [ { "text": "1" }, { "text": "[45e] Hal", "tagged": true } ],
              "actions": [ { "label": "Stop", "text": "mds stop 1", "confirm": true } ] } ] } ] } ] } ] } ] }
```

| Type | Draws | Keys |
| --- | --- | --- |
| `bar` | A bar across the tab; one holding `segments` is the tab's mode bar | `items`: the controls below |
| `segments` | Joined buttons, the one with `on` underlined | `items`: `label`, `run`, `on` |
| `chips` | Toggles, AccentFill while `on` | `items`: `label`, `run`, `on` |
| `search` | A field; Enter sends `run` with `{value}` filled, or, with `id`, filters that table on the client | `placeholder`, `current`, `run` or `id`, `width` |
| `dropdown` | A dropdown; a pick sends `run` with `{value}` filled | `choices` (as an option's `values`), `current`, `placeholder` (shown while nothing is picked), `width` |
| `button` | A slanted button | `label`, `run`, `primary`, `confirm` |
| `text`, `spacer` | Words in a bar, and room that pushes what follows to the right | `text`, `tone` |
| `columns` | Scrolling columns side by side under the bars | `items`: `column` blocks with `width` (0 grows), `rail`, `items` |
| `entries` | The classic list, options and help, from the page's `groups` | none |
| `table` | A header, then sections that fold, rows of cells and each row's buttons | `id`, `columns` (`label`, `width` or `weight`), `items`: `section` (`label`, `swatch`, `folded`, `items`: `row`) |
| `row` | One line of a table | `items`: cells with `text`, `tone`, `tagged` (a player name, tag in Gold); `actions` (`label`, `text`, `confirm`) |
| `facts` | Label and value lines | `items`: `label`, `text` |
| `heading`, `note` | A section heading, a paragraph | `text`; a note's `tone` |
| `status` | Your tab's live state in Ok, with one action | `text`, `actions` (the first one) |

- **Tones** are `dim`, `ok`, `refused` and `staged`. Anything else reads as plain text. The words must say what the
  color shows.
- **`{value}`** in a `run` is filled with what the player typed or picked. Newlines, `;` and double quotes are taken out first, so a
  value never becomes a second command. Run text is still hostile input on your server.
- **`confirm`** asks twice; the run text is the confirm's key.
- **An unknown `type`** is skipped by an XUI that doesn't know it, so a newer revision's block never breaks an older
  XUI.
- **Positions** follow the rule under Messages: build each player's blocks for that player.
- **Size:** a blocks page goes in parts like any page over 60,000 bytes. Shared options don't apply to table rows, so
  keep rows short.
