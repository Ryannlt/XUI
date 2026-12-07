using System;

namespace Xui.Features.Settings
{
    // Range draws a slider with a number box, Count and Free a stepper, Sides one stepper per side, Classes a chip per class per side.
    public enum SettingKind
    {
        Switch,
        Choice,
        Text,
        Count,
        Range,
        Free,
        Sides,
        Classes,
    }

    public sealed class SettingChoice
    {
        public SettingChoice(string value, string label)
        {
            Value = value;
            Label = label;
        }

        public string Value { get; }

        public string Label { get; }
    }

    // One server variable the Settings tab offers, as the agreed mockup describes it (Source~/settings.json).
    public sealed class SettingSpec
    {
        private const string ClosedMark = "!";

        public SettingSpec(string name, string label, SettingKind kind)
        {
            Name = name;
            Label = label;
            Kind = kind;
        }

        public string Name { get; }

        public string Label { get; }

        public SettingKind Kind { get; }

        public string Category { get; set; } = string.Empty;

        // The game's startup value as get prints it, empty when the lookup found none.
        public string Default { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Section { get; set; } = string.Empty;

        // x, %, s, m, ms or a degree sign; a % setting holds a fraction from 0 to 1.
        public string Unit { get; set; } = string.Empty;

        // The slider's range only: the game takes any number, and the number box does too.
        public double Min { get; set; }

        public double Max { get; set; }

        public double Step { get; set; } = 1;

        public SettingChoice[] Choices { get; set; } = Array.Empty<SettingChoice>();

        // The server config key that writes this variable, shown in the help column.
        public string ConfigKey { get; set; } = string.Empty;

        // Set by the rotation itself (its own keys, caps and classes), so a config value for it is never a change to point out.
        public bool RotationRequired { get; set; }

        // The variable also takes a player id, which the Commands tab's Players category sets.
        public bool PerPlayer { get; set; }

        public bool HasDefault => Default.Length > 0;

        // The closed class list is written from the open one, never on its own.
        public bool IsReadOnly => Name.StartsWith(ClosedMark, StringComparison.Ordinal);

        public bool IsPercent => Unit == "%";
    }

    public sealed class SettingCategory
    {
        public SettingCategory(string name, bool superadminDefault, SettingSpec[] settings)
        {
            Name = name;
            SuperadminDefault = superadminDefault;
            Settings = settings;
            foreach (SettingSpec setting in settings) setting.Category = name;
        }

        public string Name { get; }

        // Network: rc admins don't get it with everything else, only a superadmin or a group granted it (Ryan, 2026-12-03).
        public bool SuperadminDefault { get; }

        public SettingSpec[] Settings { get; }
    }
}
