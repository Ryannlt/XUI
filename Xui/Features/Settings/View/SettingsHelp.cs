using TMPro;
using UnityEngine;
using Xui.Features.Settings.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Settings.View
{
    // The right column: the hovered setting's help, its value now and its default, the variable, the config key, where its value comes from, and Back to default.
    public sealed class SettingsHelp
    {
        private const float FactLabel = 96f;
        private const float BoxPad = 9f;
        private const float FactGap = 4f;
        private const double Percent = 100;

        private readonly Widgets _w;
        private readonly SettingsPresenter _presenter;
        private Transform _column;

        public SettingsHelp(Widgets widgets, SettingsPresenter presenter)
        {
            _w = widgets;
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

            Widgets.Clear(_column);
            Build(_column);
        }

        private void Intro(Transform column)
        {
            _w.Text(column, "Settings", TextStyle.Heading);
            Paragraph(column, "The game's server variables, grouped by what they change. Point at a setting to read what it does, its default and where its value comes from.", TextStyle.Small);
            Box(column, "Pick in the bottom bar whether a change is persistent, kept until a restart, or for this rotation only. Nothing is written to a file: a restart clears every change, and a rotation's config always wins.", Palette.Dim);
            Box(column, "Pin a setting with the star before its name to keep it under Favorites at the top. Commands has its own Favorites.", Palette.Dim);
        }

        private void About(Transform column, SettingSpec setting)
        {
            Paragraph(column, setting.Label, TextStyle.Heading);
            if (setting.Description.Length > 0) Paragraph(column, setting.Description, TextStyle.Small);
            Facts(column, setting);
            if (SettingRules.HasConfig(setting, _presenter.Data, out string config)) Box(column, ConfigText(setting, config), Palette.Gold);
            if (SettingsState.IsPerSide(setting)) Box(column, "The game clears this on every map change. What shows is what XUI or the config set this map.", Palette.Dim);
            if (setting.HasDefault && SettingRules.IsChanged(setting, _presenter.Data)) _w.Press(column, new ButtonSpec("Back to default", () => _presenter.BackToDefault(setting)));
        }

        // The facts sit in their own tight block, a line apart, as the mockup's two-column grid has them.
        private void Facts(Transform parent, SettingSpec setting)
        {
            GameObject block = _w.Node("Facts", parent);
            _w.Column(block, FactGap);
            Transform column = block.transform;
            if (!SettingsState.IsPerSide(setting)) Fact(column, "Now", Shown(setting, _presenter.Now(setting)));
            if (setting.HasDefault) Fact(column, "Default", Shown(setting, SettingRules.DefaultOf(setting)));
            if (_presenter.IsStaged(setting) && !SettingsState.IsPerSide(setting)) Fact(column, "After Apply", Shown(setting, _presenter.ValueOf(setting)));
            if (_presenter.Data.Scopes.TryGetValue(setting.Name, out SettingKeep keep)) Fact(column, "Lasts", keep == SettingKeep.Keep ? "Persistent, until a restart" : "This rotation only");
            Fact(column, "Variable", setting.Name);
            if (setting.ConfigKey.Length > 0) Fact(column, "Config key", setting.ConfigKey);
            if (setting.PerPlayer) Fact(column, "Per player", "In Commands, Players");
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

        private void Fact(Transform column, string label, string value)
        {
            GameObject row = _w.Node(label, column);
            _w.Row(row, Sizes.Gap).childAlignment = TextAnchor.UpperLeft;
            TextMeshProUGUI name = _w.Paragraph(row.transform, label, TextStyle.SmallDim);
            Widgets.Size(name.gameObject, FactLabel, 0f);
            TextMeshProUGUI text = _w.Paragraph(row.transform, value, TextStyle.Small);
            text.richText = false;
            Widgets.Size(text.gameObject, 0f, 0f).flexibleWidth = 1f;
        }

        private void Paragraph(Transform column, string text, TextStyle style) => _w.Paragraph(column, text, style).richText = false;

        private void Box(Transform column, string text, Color color)
        {
            GameObject box = _w.Node("Box", column);
            _w.Box(box, UnityEngine.Color.clear, color).raycastTarget = false;
            _w.Column(box, 0f, Widgets.Even(BoxPad));
            _w.Paragraph(box.transform, text, TextStyle.Small.Colored(color)).richText = false;
        }
    }
}
