using System;
using System.Collections.Generic;
using System.Linq;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Shared.Panel.Join
{
    // One command, declared once: its row in XUI, its typed rc, its grant and its checks all come from here.
    public sealed class ModuleCommand
    {
        private readonly Action<CommandCall> _run;
        private string _button = "Run";
        private bool _confirms;

        public ModuleCommand(string name, string label, Action<CommandCall> run)
        {
            Name = name;
            Label = label;
            _run = run;
        }

        // The word after your key in the rc and in the grant. Groups keep grants by it, so never rename it; the label may change.
        public string Name { get; }
        public string Label { get; }
        public string Help { get; private set; } = string.Empty;
        public ModuleAccess Access { get; private set; }
        public bool IsListed { get; private set; } = true;
        public List<PanelOption> Options { get; } = new();

        // Shown beside the command: what it does, in one or two plain sentences.
        public ModuleCommand Describe(string help)
        {
            Help = help;
            return this;
        }

        // Granted when you don't say. AdminsOnly for anything dangerous and anything that shows where players are.
        public ModuleCommand For(ModuleAccess access)
        {
            Access = access;
            return this;
        }

        // confirm asks twice, for what can't be undone.
        public ModuleCommand Button(string label, bool confirm = false)
        {
            _button = label;
            _confirms = confirm;
            return this;
        }

        // For a command only your own tab's buttons run: it is checked the same way, but gets no row in the Commands tab.
        public ModuleCommand OnlyInTab()
        {
            IsListed = false;
            return this;
        }

        // XUI finds the player by name, tag or id. The id has to be someone the caller may act on.
        public ModuleCommand Player(string name, string label, string description) =>
            Option(new PanelOption { Name = name, Label = label, Description = description, Type = OptionTypes.Player });

        public ModuleCommand Number(string name, string label, double start, Limits limits, string description) => Option(Numbers(name, label, limits, (start, description)));

        // The first choice is the one picked at the start. Give a choice a Label when its value isn't plain words.
        public ModuleCommand Choice(string name, string label, string description, params PanelChoice[] choices)
        {
            var option = new PanelOption { Name = name, Label = label, Description = description, Type = OptionTypes.Set, Value = choices[0].Value };
            option.Values.AddRange(choices);
            return Option(option);
        }

        public ModuleCommand Switch(string name, string label, string description) => Option(new PanelOption { Name = name, Label = label, Description = description, Type = OptionTypes.Flag });

        // Takes the rest of the line, so it has to be the last option. It may arrive empty.
        public ModuleCommand Text(string name, string label, string description) =>
            Option(new PanelOption { Name = name, Label = label, Description = description, Type = OptionTypes.Text, Optional = true });

        // Any option the protocol has, as XUI-PROTOCOL.md lists them.
        public ModuleCommand Option(PanelOption option)
        {
            if (Options.Exists(o => o.Type == OptionTypes.Text)) throw new InvalidOperationException($"{Name}: a text option takes the rest of the line, so nothing can come after it.");

            Options.Add(option);
            return this;
        }

        public static PanelOption Numbers(string name, string label, Limits limits, (double Start, string Description) rest) => new()
        {
            Name = name, Label = label, Description = rest.Description, Type = OptionTypes.Number, Typed = true, Value = OptionReader.TextOf(rest.Start),
            Min = limits.Min, Max = limits.Max, Step = limits.Step,
        };

        // Throws whatever your method throws; ModuleLink catches and logs it.
        public void Run(CommandCall call) => _run(call);

        public PanelEntry Entry(string key) => new()
        {
            Id = Name, Label = Label, Help = Help, Command = $"{key} {Name}", Run = _button, Confirm = _confirms, Options = Options.Select(WithPlace).ToList(),
        };

        // What can't be empty goes in by its place, as an admin would type it; anything after an option that can goes in by name.
        // Each row gets its own copy, so a page that changes one never changes what was declared.
        private PanelOption WithPlace(PanelOption option)
        {
            PanelOption row = SharedOptions.Expand(option, option.Value);
            row.Positional = Options.TakeWhile(o => o != option).Append(option).All(o => o.Type == OptionTypes.Text || (o.Type != OptionTypes.Flag && !o.Optional && o.When.Count == 0));
            row.Word &= row.Positional;
            return row;
        }
    }
}
