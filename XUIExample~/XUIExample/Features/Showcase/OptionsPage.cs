using System.Collections.Generic;
using System.Linq;
using XUIExample.Shared.Panel.Join;
using XUIExample.Shared.Panel.Protocol;
using XUIExample.Shared.Players;

namespace XUIExample.Features.Showcase
{
    // The classic page, here as an entries block under a note: a list on the left, the picked row's options beside it, their help on the right.
    // Every option type is here. Run answers with the values that arrived, so you can see what each control sends.
    public sealed class OptionsPage
    {
        private const string Here = "here";

        private readonly ModuleLink _xui;
        private readonly PlayerBook _players;
        private readonly List<(string Group, ModuleCommand Command)> _rows = new();

        public OptionsPage(ModuleLink xui, PlayerBook players)
        {
            _xui = xui;
            _players = players;
            Numbers();
            Choices();
            Places();
            Words();
        }

        private ModuleCommand Echo(string group, string name, string label, string help)
        {
            ModuleCommand command = null;
            command = new ModuleCommand(name, label, call => call.Reply($"Got {string.Join(", ", command.Options.Select(o => $"{o.Name} {Shown(call.Text(o.Name))}"))}."))
                .Describe(help).For(ModuleAccess.AdminsOnly).OnlyInTab();
            _rows.Add((group, _xui.Command(command)));
            return command;
        }

        private static string Shown(string value) => value.Length > 0 ? value : "(left out)";

        private void Numbers()
        {
            Echo("Numbers", "numbers", "Numbers", "How a number is drawn depends on its range.")
                .Option(new PanelOption { Name = "count", Label = "Count", Type = OptionTypes.Number, Min = 1, Max = 10, Step = 1, Value = "3", Description = "A whole number over a span of 20 or less gets a stepper." })
                .Option(new PanelOption { Name = "distance", Label = "Distance", Type = OptionTypes.Number, Min = 1, Max = 60, Step = 1, Value = "12", Description = "A wider range gets a slider." })
                .Option(new PanelOption { Name = "force", Label = "Force", Type = OptionTypes.Number, Min = 0, Max = 10, HardMax = 100, Step = 0.5, Typed = true, Value = "5", Description = "typed adds a box, which takes values past the slider up to hardMax." })
                .Option(new PanelOption { Name = "time", Label = "Time", Type = OptionTypes.Number, Min = 0, Max = 900, Step = 15, Clock = true, Value = "240", Description = "clock shows seconds as minutes and seconds. Seconds are sent." })
                .Option(new PanelOption { Name = "port", Label = "Port", Type = OptionTypes.Number, Min = 1, HardMax = 65535, Value = "20100", Description = "Without max it is a plain box." });
        }

        // An optional choice shows what happens when it is left alone, and when shows an option only while another has one of the listed values.
        private void Choices()
        {
            ModuleCommand command = Echo("Choices", "choices", "Choices", "Pick Group as the target and another option appears.").Button("Choose");
            command.Option(Set("target", "Target", "segments suits two to four short choices.", "player", "group")).Options.Last().Segments = true;
            PanelOption size = Set("size", "Size", "Shown only while the target is a group. stepper suits values in order.", "2v2", "3v3", "4v4", "5v5");
            size.Stepper = true;
            size.When["target"] = new List<string> { "group" };
            PanelOption facing = Set("facing", "Facing", "A dropdown. Across is offered only for a group.", "north", "south", "across");
            facing.Word = true;
            facing.Values[0].Description = "Facing north.";
            facing.Values[2].When["target"] = new List<string> { "group" };
            PanelOption drill = Set("drill", "Drill", "name lists things that exist.", "flank", "wall");
            drill.Type = OptionTypes.Name;
            PanelOption weather = Set("weather", "Weather", "Left alone it says what the mod uses instead.", "Clear", "Rain");
            (weather.Value, weather.Optional, weather.Setting, weather.SettingValue) = (string.Empty, true, "exampleWeather", "Clear");
            command.Option(facing).Option(size).Option(drill).Option(weather);
        }

        private void Places()
        {
            Echo("Places and players", "places", "Places", "Arenas come from the page, with their colors. Players are found by name, tag or id.")
                .Option(new PanelOption { Name = "arena", Label = "Arena", Type = OptionTypes.Arena, Value = "1", Description = "One arena." })
                .Option(new PanelOption { Name = "arenas", Label = "Arenas", Type = OptionTypes.Arenas, Value = "1,2", Description = "Any number of them." })
                .Option(new PanelOption { Name = "point", Label = "Where", Type = OptionTypes.Point, Value = Here, HereValue = Here, Description = "A point on the map, or where you stand." })
                .Option(new PanelOption { Name = "who", Label = "Who", Type = OptionTypes.Player, Optional = true, Description = "Only you, or someone you outrank." });
        }

        private void Words()
        {
            Echo("Words and colors", "words", "Words", "Text takes the rest of the line, so it comes last.")
                .Switch("loud", "Loud", "On sends the option's name, off sends nothing.")
                .Option(new PanelOption { Name = "color", Label = "Color", Type = OptionTypes.Color, Value = "60,140,255", SettingValue = "255,60,60", Description = "Red, green and blue from 0 to 255." })
                .Option(new PanelOption { Name = "title", Label = "Title", Type = OptionTypes.Name, Free = true, Optional = true, DefaultLabel = "None", Placeholder = "One word", Description = "free lets a new name be typed." })
                .Text("words", "Message", "Anything at all.");
        }

        private static PanelOption Set(string name, string label, string description, params string[] values)
        {
            var option = new PanelOption { Name = name, Label = label, Description = description, Type = OptionTypes.Set, Value = values[0] };
            foreach (string value in values) option.Values.Add(new PanelChoice { Value = value, Label = char.ToUpperInvariant(value[0]) + value.Substring(1) });
            return option;
        }

        public PanelPage Build()
        {
            var note = new PanelBlock { Type = BlockTypes.Note, Text = "Pick a row, change its options and press its button. The line at the bottom shows what the server got.", Tone = "dim" };
            var page = new PanelPage { Page = "Options", Layout = BlockTypes.Layout, Blocks = { note, new PanelBlock { Type = BlockTypes.Entries } }, Arenas = { new PanelArena { Number = 1, Color = "#FF0000" }, new PanelArena { Number = 2, Color = "#3C5CFF" }, new PanelArena { Number = 3, Color = "#FFFF00" } } };
            page.Players.AddRange(_players.All);
            foreach (IGrouping<string, (string Group, ModuleCommand Command)> rows in _rows.GroupBy(row => row.Group))
            {
                var group = new PanelGroup { Name = rows.Key };
                group.Entries.AddRange(rows.Select(row => _xui.RowOf(row.Command)));
                page.Groups.Add(group);
            }
            return page;
        }
    }
}
