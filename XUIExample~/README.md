# XUI Example

*A small mod that works with **XUI**. Load it to see what XUI can do, and copy from it for your own.*

It has two parts, and you can delete either one.

| Part | Folder | Shows |
| --- | --- | --- |
| Greeter | `XUIExample/Features/Greeter` | A small mod with three commands and three settings. They sit in XUI's own tabs. |
| Showcase | `XUIExample/Features/Showcase` | A tab with every block, option and list row XUI can draw. |

## Trying it

1. Download this repo and put it in `Assets/Mods` in your HBox project. Name the folder `XUIExample`.
2. Build it with HBox's Script Wizard.
3. Load it on a server together with XUI.
4. Join as an admin and open XUI with F5.

You find it in three places:

* Commands, under Mods: the Example pill.
* Settings, in the Mods section.
* The Example tab.

The line at the bottom of XUI shows what each press sent and what the mod answered.

## Where to look

| To learn how to | Read |
| --- | --- |
| Join XUI and forward the callbacks | `XUIExample/XUIExampleMod.cs` |
| Declare commands and settings | `Features/Greeter/GreeterFeature.cs` |
| Lay out a tab with bars, tables and columns | `Features/Showcase/BlocksPage.cs` |
| Use every kind of option | `Features/Showcase/OptionsPage.cs` |
| Build rows inside rows | `Features/Showcase/ListsPage.cs` |
| Make forms that wait for Apply | `Features/Showcase/StagedPage.cs` |

`Shared/Panel/Join` and `Shared/Panel/Protocol` are the two folders your mod needs. Copy them and don't change them.

## License

MIT. Copy what you need into your own mod, whatever license that has, and keep the [LICENSE](LICENSE) file with it.

## Guides

* [Modding guide](https://github.com/Ryannlt/XUI/blob/main/docs/modding.md): step by step, from a copy of this folder to your own mod.
* [AGENTS.md](AGENTS.md): the same for a coding agent. Give it to yours.
* [XUI-PROTOCOL.md](https://github.com/Ryannlt/XUI/blob/main/XUI-PROTOCOL.md): every message, page and key.

## Commands and settings

```
rc example greet 12
rc example greetall
rc example mine
rc example set delay 5
rc example set onspawn off
rc example set text Welcome, {name}.
```

```text
mod_variable XUIExample:onspawn:true
mod_variable XUIExample:text:Welcome, {name}.
mod_variable XUIExample:delay:3
```
