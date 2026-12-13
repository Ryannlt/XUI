# Using XUI

## Opening the panel

| Device | Open | Close |
| --- | --- | --- |
| Keyboard | F5 | F5 or the X |
| Pad | Hold d-pad down for half a second | B, once nothing is open inside the panel |

Anyone can open the panel. What you see and can run depends on your rank. [Groups and ranks](groups.md) explains them.

## Tabs

| Tab | What it does |
| --- | --- |
| Commands | The server console commands an admin uses, sorted into Players, Weapons, Teleport, Fun, Chat, Round, World, Bots, Ships, Horses and Server. Each has a form with dropdowns, steppers, switches and a Find a player field. Only messages, reasons and names are typed. Commands the Maps, Settings, Bans and Logs tabs run don't show here, and developer commands are left out (Any command still runs them). A command the game adds in an update shows up under Other with a plain text box. Mods without a tab of their own have a pill each at the end, under Mods. The Mods button at the top shows only those. |
| Settings | Three sections. Server has the game's server variables in 11 categories. Changes wait until Apply. Persistent keeps them until a restart. This rotation only puts them back at the next map. A config line always wins at the next map load. Mods has the settings of mods without a tab. Their changes last until the map changes, and the help shows the config line that keeps a value. Appearance is open to every player and changes only your own panel: theme, accent, custom colors, text size, weight and brightness, fonts, compact mode, the key hint beside the compass and where the window opens. It applies at once and is saved on your PC. |
| Players | Everyone on the server by side or by regiment, with search. Pick a row for its actions: teleport, revive, slay, mute, message, warn, kick, ban and All commands. |
| Maps | The rotations from your server config, the next one, and every map the server can load with its modes and factions. Go to a rotation, restart it, queue it for when the round ends, or load any map. |
| Groups | Superadmins only. Groups, their parent, immunity, grants and restrictions, and who is in each. |
| Bans | XUI's bans, mutes, warnings and the record of admin actions. Timed bans kick on join. Permanent bans also go in the game's ban list. Rules sets the warning steps and the ban list file. |
| Logs | Kills, damage, chat, joins, admin use and rounds, kept for the last rounds and in day files. Server files shows the game's own log files with IPs masked. Setup is superadmin only. |

Mods such as MDS and Closing Circle add tabs of their own after these.

* Pick an entry in a list on the left. Its options open beside it.
* The bar at the bottom shows what was sent and what the server said. Green means it ran. Red means it was refused, with the reason.
* Buttons that kick, ban, change the map, restart or shut down ask twice.
* Stars pin favorites in Commands and Settings. Each player keeps their own.
* A player without a group gets Players, the list with no actions, and Settings, where Server shows how to unlock more and Appearance is theirs. They also get Commands when a mod has one for everyone.

## Pad controls

| Button | Does |
| --- | --- |
| D-pad or left stick | Moves. Left and right change a slider, stepper or dropdown. |
| A or Cross | Selects, opens a dropdown, or opens the pad keyboard on a field |
| B or Circle | Closes a list or the keyboard, steps back, folds a group, then closes the panel |
| LB and RB | Top tabs |
| LT and RT | The sections at the top of a tab |
| Y or Triangle | The tab's search field |
| X or Square | Pins the selected row as a favorite |
| Right stick | Scrolls |

The hints at the bottom name what each press does on the selected control.
