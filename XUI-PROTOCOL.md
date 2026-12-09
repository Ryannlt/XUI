# XUI protocol, version 1

How a mod adds its own tab to XUI's admin panel. Your mod needs no client code: XUI draws the tab from the pages your
server sends. Copy `Xui/Shared/Panel/Protocol` into your mod (change the namespace), or write the same messages yourself.

## Finding each other

No API gives a mod its own id or lists the loaded mods, so the server halves meet in the server's scene.

1. **Learn your own id.** Write any value to your own synced store from your first tick after load (a write inside
   `OnModLoaded` is never echoed to the server). `OnServerModSyncedSessionDataChanged` then fires with your id as
   `modId`. Write a new value each try: an identical value isn't replicated, so it isn't echoed.
2. **Announce yourself.** Under a root GameObject named `AdminPanel.Registry` (make it if it's missing), add a child
   named `module <key> <your id> v1`. `<key>` is your mod's short name, lowercase, one word. Remove it on unload.
3. **Find XUI.** Look for a child named `host <id> v1` once a second until you find it, then call
   `RegisterModMessageListener(<that id>)`.
4. **Tell your clients** by writing `Panel.Host` to your store: XUI's id, or `none` if it never turns up. A client that
   reads `none` may show its own panel instead.

XUI writes `Panel.Modules` to its own store (`key=id` lines) so its clients listen on your channel.

## Messages

Every message goes on its sender's own channel.

| Name | From | Payload | Your server does |
| --- | --- | --- | --- |
| `Panel.Hello` | XUI's client, on XUI's channel | the protocol version | Sends that player every page of your tab |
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
- **Enemy positions** only ever go to superadmins: players on the server's admin list or logged in with rc. No group
  grant changes that.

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

- A tab with `pageCount` above 1 gets a row of page tabs. Send each page as its own message.
- `layout` and `data` are for XUI's own tabs: a page with a layout XUI knows (`groups` and `players` so far) is drawn by that
  view from `data`, a JSON text, instead of as list and option columns. A module leaves both out.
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
