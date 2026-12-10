using System.Collections.Generic;
using UnityEngine;
using Xui.Features.Settings.Client;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Settings.View
{
    // The right column: what the hovered setting does, its facts, and why its value is what it is; with nothing hovered, how the tab works.
    public sealed class SettingsHelp
    {
        private const double Percent = 100;

        private readonly UiKit _kit;
        private readonly SettingsPresenter _presenter;
        private Transform _column;

        public SettingsHelp(UiKit kit, SettingsPresenter presenter)
        {
            _kit = kit;
            _presenter = presenter;
        }

        public void Build(Transform column)
        {
            _column = column;
            SettingSpec setting = _presenter.PickedSetting();
            if (setting == null) Intro(column);
            else About(column, setting);
        }

        // Hovering a row redraws only this column.
        public void Refresh()
        {
            if (_column == null) return;

            KitParts.Clear(_column);
            Build(_column);
        }

        private void Intro(Transform column)
        {
            _kit.Parts.Text(column, "Settings", TextStyle.Heading);
            _kit.Frames.Note(column, "The game's server variables, grouped by what they change. Point at a setting to read what it does, its default and where its value comes from.", TextStyle.Small);
            _kit.Frames.Callout(column, "Pick in the bottom bar whether a change is persistent, kept until a restart, or for this rotation only. Nothing is written to a file: a restart clears every change, and a rotation's config always wins.", false);
            _kit.Frames.Callout(column, "Pin a setting with the star before its name to keep it under Favorites at the top. Commands has its own Favorites.", false);
        }

        private void About(Transform column, SettingSpec setting)
        {
            _kit.Frames.Note(column, setting.Label, TextStyle.Heading);
            if (setting.Description.Length > 0) _kit.Frames.Note(column, setting.Description, TextStyle.Small);
            _kit.Frames.Facts(column, Facts(setting));
            if (SettingRules.HasConfig(setting, _presenter.Data, out string config)) _kit.Frames.Callout(column, ConfigText(setting, config), true);
            if (SettingsState.IsPerSide(setting)) _kit.Frames.Callout(column, "The game clears this on every map change. What shows is what XUI or the config set this map.", false);
            if (setting.HasDefault && SettingRules.IsChanged(setting, _presenter.Data)) _kit.Buttons.Press(column, new ButtonSpec("Back to default", () => _presenter.BackToDefault(setting)));
        }

        private List<(string, string)> Facts(SettingSpec setting)
        {
            var facts = new List<(string, string)>();
            if (!SettingsState.IsPerSide(setting)) facts.Add(("Now", Shown(setting, _presenter.Now(setting))));
            if (setting.HasDefault) facts.Add(("Default", Shown(setting, SettingRules.DefaultOf(setting))));
            if (_presenter.IsStaged(setting) && !SettingsState.IsPerSide(setting)) facts.Add(("After Apply", Shown(setting, _presenter.ValueOf(setting))));
            if (_presenter.Data.Scopes.TryGetValue(setting.Name, out SettingKeep keep)) facts.Add(("Lasts", keep == SettingKeep.Keep ? "Persistent, until a restart" : "This rotation only"));
            facts.Add(("Variable", setting.Name));
            if (setting.ConfigKey.Length > 0) facts.Add(("Config key", setting.ConfigKey));
            if (setting.PerPlayer) facts.Add(("Per player", "In Commands, Players"));
            return facts;
        }

        private static string ConfigText(SettingSpec setting, string value)
        {
            string part = setting.RotationRequired ? " as part of the rotation itself" : string.Empty;
            return $"The server config sets this to {Shown(setting, value)} on this rotation{part}. A change here lasts until the next map loads, then the config's value comes back.";
        }

        // A switch reads On or Off, a choice its label, a % fraction as a percent, any other number with its unit.
        public static string Shown(SettingSpec setting, string value)
        {
            if (string.IsNullOrEmpty(value)) return "Not set this map";
            if (setting.Kind == SettingKind.Switch) return string.Equals(value, SettingValues.True, System.StringComparison.OrdinalIgnoreCase) ? "On" : "Off";

            SettingChoice choice = System.Array.Find(setting.Choices, c => string.Equals(c.Value, value, System.StringComparison.OrdinalIgnoreCase));
            if (choice != null) return choice.Label;
            if (setting.IsPercent && SettingValues.TryRead(value, out double fraction)) return SettingValues.Write(fraction * Percent) + "%";

            return setting.Unit.Length > 0 ? $"{value} {setting.Unit}" : value;
        }
    }
}
