using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Settings.Client
{
    // The Mods section's state on the client: the search, the open pills and the hovered setting.
    // Values and waiting changes are the panel's own, as on any module's staged page, so Apply sends each mod its own.
    public sealed class ModSettingsPresenter
    {
        private readonly PanelPresenter _panel;
        private string _hoveredModule = string.Empty;

        // Every pill starts folded, as in the Server section.
        private readonly HashSet<string> _open = new(StringComparer.OrdinalIgnoreCase);

        public ModSettingsPresenter(PanelPresenter panel)
        {
            _panel = panel;
        }

        public string Search { get; private set; } = string.Empty;

        // Null until the pointer or the pad has been on a setting.
        public PanelEntry Hovered { get; private set; }

        public int StagedCount => _panel.StagedCount;

        public string WaitingText => StagedCount == 0
            ? "No changes. A change lasts until the map changes."
            : $"{StagedCount} change{(StagedCount == 1 ? string.Empty : "s")} waiting. Lasts until the map changes.";

        public void SetSearch(string text) => Change(() => Search = (text ?? string.Empty).Trim());

        public bool IsOpen(PanelGroup group) => Search.Length > 0 || _open.Contains(group.Name);

        public void Toggle(PanelGroup group) => Change(() =>
        {
            if (!_open.Remove(group.Name)) _open.Add(group.Name);
        });

        public List<PanelEntry> Shown(PanelGroup group) => group.Entries.FindAll(Matches);

        // The page comes again after every change, so the hovered setting is found on the new one by its name.
        public void Show(PanelPage page)
        {
            if (Hovered == null) return;

            string name = EntryIndex.NameOf(Hovered);
            Hovered = null;
            foreach (PanelGroup group in page.Groups)
            {
                PanelEntry same = group.Entries.Find(entry => EntryIndex.NameOf(entry) == name && _panel.PageOf(entry).Module == _hoveredModule);
                if (same != null) Hovered = same;
            }
        }

        // False when it is already the one, so a still pointer redraws nothing.
        public bool Hover(PanelEntry entry)
        {
            if (Hovered == entry) return false;

            Hovered = entry;
            _hoveredModule = _panel.PageOf(entry).Module;
            return true;
        }

        public static PanelOption OptionOf(PanelEntry entry) => entry.Options[0];

        // What the server has differs from what the config gave it.
        public static bool IsChanged(PanelEntry entry)
        {
            PanelOption option = OptionOf(entry);
            return option.ConfigValue.Length > 0 && !OptionRules.Same(option, option.Value, option.ConfigValue);
        }

        public bool IsStaged(PanelEntry entry) => _panel.IsStaged(entry);

        public void BackToConfig(PanelEntry entry)
        {
            _panel.SetValue(entry, OptionOf(entry), OptionOf(entry).ConfigValue);
            _panel.Refresh();
        }

        public List<(string Key, string Value)> FactsOf(PanelEntry entry)
        {
            PanelOption option = OptionOf(entry);
            var facts = new List<(string, string)> { ("Mod", _panel.ModOf(entry)), ("Now", Words(option, option.Value)) };
            if (option.ConfigValue.Length > 0) facts.Add(("Config", Words(option, option.ConfigValue)));
            if (IsStaged(entry)) facts.Add(("After Apply", Words(option, _panel.ValueOf(entry, option))));
            return facts;
        }

        // A switch reads On or Off, a choice its label, a number with its unit.
        public static string Words(PanelOption option, string value)
        {
            if (option.Type == OptionTypes.Flag) return value == CommandText.On ? "On" : "Off";
            if (value.Length == 0) return "Empty";

            PanelChoice choice = option.Values.Find(c => string.Equals(c.Value, value, StringComparison.OrdinalIgnoreCase));
            if (choice != null) return choice.Label;
            return option.Unit.Length > 0 ? $"{value} {option.Unit}" : value;
        }

        private bool Matches(PanelEntry entry) =>
            entry.Options.Count > 0 && (Search.Length == 0 || Has(entry.Label) || Has(EntryIndex.NameOf(entry)) || Has(entry.Help) || Has(_panel.ModOf(entry)));

        private bool Has(string text) => text.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0;

        private void Change(Action change)
        {
            change();
            _panel.Refresh();
        }
    }
}
