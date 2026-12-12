using System.Collections.Generic;
using System.Linq;
using XUIExample.Shared.Panel.Join;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Features.Showcase
{
    // A screen laid out from blocks: a bar, a live status, a narrow column of facts and a table with buttons in its rows.
    // The fights are made up. Press things: the server changes its state and the page comes back with it.
    public sealed class BlocksPage
    {
        private const string TableId = "fights";
        private const int SideWidth = 300;
        private const int ArenaWidth = 90;

        private static readonly (int Arena, string Swatch, string First, string Second)[] Fights =
        {
            (1, "#FF0000", "[45e] Hal", "[2ndLG] Mira"), (2, "#3C5CFF", "Pike", "[45e] Ott"), (3, "#FFFF00", "[7.Fuß] Corin", "Wren"),
        };

        private readonly HashSet<int> _stopped = new();
        private bool _history;
        private bool _tags = true;
        private string _side = "Both";
        private string _noted = string.Empty;

        public BlocksPage(ModuleLink xui)
        {
            ShowcaseFeature.ForTab(xui, "mode", call => _history = call.Text("mode") == "history")
                .Choice("mode", "Mode", "Which fights to list.", new PanelChoice { Value = "live" }, new PanelChoice { Value = "history" });
            ShowcaseFeature.ForTab(xui, "tags", _ => _tags = !_tags);
            ShowcaseFeature.ForTab(xui, "side", call => _side = call.Text("side")).Choice("side", "Side", "Whose fights.", Sides());
            ShowcaseFeature.ForTab(xui, "note", call => _noted = call.Text("words")).Text("words", "Words", "What to note down.");
            ShowcaseFeature.ForTab(xui, "stop", Stop).Number("arena", "Arena", 1, new Limits(1, Fights.Length), "Whose fight to stop.");
            ShowcaseFeature.ForTab(xui, "stopall", _ => _stopped.UnionWith(Fights.Select(fight => fight.Arena)));
            ShowcaseFeature.ForTab(xui, "restart", _ => _stopped.Clear());
        }

        private void Stop(CommandCall call)
        {
            int arena = (int)call.Number("arena");
            if (_stopped.Add(arena)) call.Reply($"Arena {arena} stopped.");
            else call.Refuse($"Arena {arena} has no fight. Restart all brings them back.");
        }

        private static PanelChoice[] Sides() => new[]
        {
            new PanelChoice { Value = "Both", Label = "Both sides" }, new PanelChoice { Value = "Attackers" }, new PanelChoice { Value = "Defenders" },
        };

        public PanelPage Build()
        {
            var columns = new PanelBlock { Type = BlockTypes.Columns, Items = { Side(), Main() } };
            return new PanelPage { Page = "Blocks", Layout = BlockTypes.Layout, Blocks = { Bar(), Status(), columns } };
        }

        // Segments and chips show what is on, and a press sends their run text. A search with an id filters that table on the player's side and sends nothing.
        private PanelBlock Bar() => new()
        {
            Type = BlockTypes.Bar,
            Items =
            {
                new PanelBlock { Type = BlockTypes.Segments, Items = { Press("Live", "mode live", !_history), Press("History", "mode history", _history) } },
                new PanelBlock { Type = BlockTypes.Search, Id = TableId, Placeholder = "Filter fights, Enter" },
                new PanelBlock { Type = BlockTypes.Chips, Items = { Press("Tags", "tags", _tags) } },
                new PanelBlock { Type = BlockTypes.Spacer },
                new PanelBlock { Type = BlockTypes.Text, Text = $"{Fights.Length} arenas", Tone = "dim" },
                new PanelBlock { Type = BlockTypes.Button, Label = "Stop all", Run = "example stopall", Primary = true, Confirm = true },
            },
        };

        private static PanelBlock Press(string label, string words, bool on) => new() { Label = label, Run = $"example {words}", On = on };

        private PanelBlock Status() => new()
        {
            Type = BlockTypes.Status, Text = $"{Fights.Length - _stopped.Count} fights running", Actions = { new PanelAction { Label = "Restart all", Text = "example restart" } },
        };

        // A dropdown or a search with a run sends the pick or the words in place of {value}.
        private PanelBlock Side()
        {
            var side = new PanelBlock { Type = BlockTypes.Dropdown, Run = "example side {value}", Current = _side, Placeholder = "Pick a side" };
            side.Choices.AddRange(Sides());
            var note = new PanelBlock { Type = BlockTypes.Search, Run = "example note {value}", Current = _noted, Placeholder = "Note something, Enter" };
            return new PanelBlock
            {
                Type = BlockTypes.Column, Width = SideWidth, Rail = true,
                Items =
                {
                    new PanelBlock { Type = BlockTypes.Heading, Text = "Server" },
                    new PanelBlock { Type = BlockTypes.Facts, Items = { Fact("Mode", _history ? "History" : "Live"), Fact("Side", _side), Fact("Noted", _noted.Length > 0 ? _noted : "Nothing yet") } },
                    new PanelBlock { Type = BlockTypes.Bar, Items = { side } },
                    new PanelBlock { Type = BlockTypes.Bar, Items = { note } },
                },
            };
        }

        private static PanelBlock Fact(string label, string text) => new() { Label = label, Text = text };

        private PanelBlock Main()
        {
            var table = new PanelBlock { Type = BlockTypes.Table, Id = TableId, Columns = { Column("Attacker", 2), Column("Defender", 2), Column("State", 1), new PanelBlock { Label = "Arena", Width = ArenaWidth } } };
            foreach ((int arena, string swatch, string first, string second) in Fights) table.Items.Add(Section((arena, swatch), (first, second)));
            var note = new PanelBlock { Type = BlockTypes.Note, Text = "Stop asks twice. A tone never stands alone: the words say what the color shows.", Tone = "dim" };
            return new PanelBlock { Type = BlockTypes.Column, Items = { table, note } };
        }

        // Columns with a weight share what the ones with a width leave.
        private static PanelBlock Column(string label, double weight) => new() { Label = label, Weight = weight };

        // A stopped arena's section starts folded; the player can still open it.
        private PanelBlock Section((int Number, string Swatch) arena, (string First, string Second) players)
        {
            bool stopped = _stopped.Contains(arena.Number);
            var row = new PanelBlock
            {
                Type = BlockTypes.Row,
                Items = { Name(players.First), Name(players.Second), new PanelBlock { Text = stopped ? "Stopped" : "Running", Tone = stopped ? "refused" : "ok" }, new PanelBlock { Text = arena.Number.ToString() } },
            };
            if (!stopped) row.Actions.Add(new PanelAction { Label = "Stop", Text = $"example stop {arena.Number}", Confirm = true });
            return new PanelBlock { Type = BlockTypes.Section, Label = $"Arena {arena.Number}", Swatch = arena.Swatch, Folded = stopped, Items = { row } };
        }

        // A tagged cell holds one player's name, and its regiment tag turns gold.
        private PanelBlock Name(string name) => new() { Text = name, Tagged = _tags };
    }
}
