using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Settings.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Settings.View
{
    // The middle column: a Favorites pill first, then a pill per category that opens in place, ULX style (xui-pill-groups).
    // Each row is the pin, the label, the setting's control and its mark (Config, Rotation, Persistent or Changed).
    public sealed class SettingsList
    {
        private const float LabelWidth = 250f;
        private const float MarksWidth = 86f;
        private const float RowInset = 22f;
        private const float TallPad = 8f;
        private const float SectionHeight = 26f;
        private const float BadgeHeight = 24f;
        private const float Half = 0.5f;

        private static readonly Dictionary<SettingMark, (string Word, Color Color)> Marks = new()
        {
            { SettingMark.Config, ("Config", Palette.Gold) }, { SettingMark.Rotation, ("Rotation", Palette.Ink) },
            { SettingMark.Kept, ("Persistent", Palette.Ok) }, { SettingMark.Changed, ("Changed", Palette.Dim) },
        };

        private readonly SettingControls _controls;
        private readonly Widgets _w;
        private readonly SettingsPresenter _presenter;
        private readonly Action _hovered;
        private readonly List<(string Name, Image Fill)> _fills = new();

        public SettingsList(SettingControls controls, SettingsPresenter presenter, Action hovered)
        {
            _controls = controls;
            _w = controls.W;
            _presenter = presenter;
            _hovered = hovered;
        }

        public void Build(Transform list)
        {
            _fills.Clear();
            List<SettingSpec> favorites = _presenter.Favorites();
            if (Pill(list, SettingsPresenter.FavoritesPill, favorites) && _presenter.IsOpen(SettingsPresenter.FavoritesPill) && favorites.Count == 0)
            {
                Note(list, "Pin a setting with the star before its name to keep it here. Your pins stay on this computer.");
            }
            int shown = 0;
            foreach (SettingCategory category in _presenter.Categories())
            {
                if (Pill(list, category.Name, new List<SettingSpec>(category.Settings))) shown++;
            }
            if (shown == 0 && _presenter.IsFiltering) Note(list, _presenter.ConfigOnly && _presenter.Search.Length == 0 ? "This rotation's config changes none of these settings." : "Nothing matches. Clear the search or the buttons above.");
        }

        // While filtering, a pill with nothing to show is left out and every other one is open.
        private bool Pill(Transform list, string name, List<SettingSpec> settings)
        {
            List<SettingSpec> rows = _presenter.Shown(settings);
            if (_presenter.IsFiltering && rows.Count == 0) return false;

            bool open = _presenter.IsOpen(name);
            PillHeader(list, name, (open, settings.Exists(_presenter.IsStaged)));
            if (!open) return true;

            string section = string.Empty;
            foreach (SettingSpec setting in rows)
            {
                if (setting.Section.Length > 0 && setting.Section != section && name != SettingsPresenter.FavoritesPill) Section(list, setting.Section);
                section = setting.Section;
                Row(list, setting);
            }
            return true;
        }

        // A pill is open or folded, and its name turns Gold while one of its settings is staged.
        private void PillHeader(Transform list, string name, (bool Open, bool Staged) state) =>
            _w.GroupPill(list, new ButtonSpec(name, () => _presenter.TogglePill(name), state.Open), state.Staged ? Palette.Gold : Palette.Ink);

        private void Row(Transform list, SettingSpec setting)
        {
            bool tall = SettingsState.IsPerSide(setting) && !setting.IsReadOnly;
            GameObject row = _w.Node(setting.Name, list);
            _w.Row(row, Sizes.Gap, new RectOffset((int)RowInset, (int)Sizes.Pad, tall ? (int)TallPad : 0, tall ? (int)TallPad : 0)).childAlignment = tall ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            if (!tall) Widgets.Size(row, 0f, Sizes.Control + Sizes.Gap);
            // A clear fill still takes the pointer, so hovering anywhere on the row shows its help.
            _fills.Add((setting.Name, _w.Box(row, _presenter.Picked == setting.Name ? Palette.Hover : Color.clear, Color.clear)));
            row.AddComponent<PointerRelay>().Entered = () =>
            {
                if (!_presenter.Pick(setting)) return;

                foreach ((string name, Image fill) in _fills) fill.color = name == _presenter.Picked ? Palette.Hover : Color.clear;
                _hovered();
            };
            _w.Pin(row.transform, _presenter.IsFavorite(setting), () => _presenter.ToggleFavorite(setting));
            Label(row.transform, setting);
            _controls.Build(Control(row.transform), setting);
            MarkOf(row.transform, setting);
        }

        private void Label(Transform row, SettingSpec setting)
        {
            TextMeshProUGUI label = _w.Text(row, setting.Label, (_presenter.IsStaged(setting) ? TextStyle.Body.Colored(Palette.Gold) : TextStyle.Body));
            label.richText = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            Widgets.Size(label.gameObject, LabelWidth, Sizes.Control).flexibleWidth = 0f;
        }

        private Transform Control(Transform row)
        {
            GameObject control = _w.Node("Control", row);
            Widgets.Size(control, 0f, 0f).flexibleWidth = 1f;
            _w.Row(control, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            return control.transform;
        }

        private void MarkOf(Transform row, SettingSpec setting)
        {
            GameObject slot = _w.Node("Mark", row);
            Widgets.Size(slot, MarksWidth, Sizes.Control);
            if (!Marks.TryGetValue(_presenter.MarkOf(setting), out (string Word, Color Color) mark)) return;

            GameObject badge = _w.Node("Badge", slot.transform);
            var rect = (RectTransform)badge.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(Half, Half);
            rect.sizeDelta = new Vector2(MarksWidth - Sizes.Gap, BadgeHeight);
            _w.Box(badge, Color.clear, mark.Color).raycastTarget = false;
            TextMeshProUGUI word = _w.Text(badge.transform, mark.Word, new TextStyle(Sizes.Tiny, mark.Color, TextAlignmentOptions.Center));
            Widgets.Stretch(word.rectTransform, 0f);
        }

        private void Section(Transform list, string name)
        {
            GameObject row = _w.Node("Section", list);
            Widgets.Size(row, 0f, SectionHeight);
            _w.Row(row, 0f, new RectOffset((int)RowInset, 0, 0, 0));
            _w.Text(row.transform, name.ToUpperInvariant(), TextStyle.SmallDim.Strong());
        }

        private void Note(Transform list, string text)
        {
            GameObject note = _w.Node("Note", list);
            _w.Column(note, 0f, Widgets.Even(Sizes.Pad));
            _w.Paragraph(note.transform, text, TextStyle.BodyDim);
        }
    }
}
