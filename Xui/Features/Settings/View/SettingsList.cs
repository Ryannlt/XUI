using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Settings.Client;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Settings.View
{
    // The middle column: a Favorites pill first, then a pill per category that opens in place, ULX style (xui-pill-groups).
    // Each row is the pin, the label, the setting's control and its mark (Config, Rotation, Persistent or Changed).
    public sealed class SettingsList
    {
        private const float LabelWidth = 250f;
        private const float MarksWidth = 100f;
        private const int RowPad = 6;
        private const float TallPad = 8f;

        private static readonly Dictionary<SettingMark, (string Word, Color Color)> Marks = new()
        {
            { SettingMark.Config, ("Config", Palette.Ink) }, { SettingMark.Rotation, ("Rotation", Palette.Ink) },
            { SettingMark.Kept, ("Persistent", Palette.Ok) }, { SettingMark.Changed, ("Changed", Palette.Dim) },
        };

        private readonly SettingControls _controls;
        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly SettingsPresenter _presenter;
        private readonly Action _hovered;
        private readonly List<(string Name, Image Fill)> _fills = new();

        // hovered redraws the help column when the pointer or the pad moves onto another row.
        public SettingsList(SettingControls controls, UiKit kit, (SettingsPresenter Presenter, Action Hovered) owner)
        {
            _controls = controls;
            _kit = kit;
            _w = kit.Parts;
            _presenter = owner.Presenter;
            _hovered = owner.Hovered;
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
            _kit.Lists.GroupEnd(list);
            return true;
        }

        // A setting's row sits inside its pill's width, as a command's does, so its highlight is never wider than the pill (Ryan, 2026-12-09).
        private GameObject Slot(Transform list, string name, bool tall)
        {
            GameObject slot = _w.Node(name, list);
            _w.Row(slot, 0f, new RectOffset((int)Sizes.RowInset, (int)Sizes.RowInset, 0, 0)).childControlHeight = true;
            GameObject row = _w.Node("Setting", slot.transform);
            KitParts.Grow(row, tall ? 0f : Sizes.Control + Sizes.Gap);
            return row;
        }

        // A pill is open or folded, and its name turns Gold while one of its settings is staged.
        private void PillHeader(Transform list, string name, (bool Open, bool Staged) state) =>
            _kit.Lists.GroupPill(list, new ButtonSpec(name, () => _presenter.TogglePill(name), state.Open), state.Staged ? Palette.Gold : Palette.Ink);

        private void Row(Transform list, SettingSpec setting)
        {
            bool tall = SettingsState.IsPerSide(setting) && !setting.IsReadOnly;
            GameObject row = Slot(list, setting.Name, tall);
            _w.Row(row, Sizes.Gap, new RectOffset(RowPad, RowPad, tall ? (int)TallPad : 0, tall ? (int)TallPad : 0)).childAlignment = tall ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            // A clear fill still takes the pointer, so hovering anywhere on the row shows its help.
            _fills.Add((setting.Name, _w.Box(row, _presenter.Picked == setting.Name ? Palette.Hover : Color.clear, Color.clear)));
            KitParts.OnHover(row, () =>
            {
                if (!_presenter.Pick(setting)) return;

                foreach ((string name, Image fill) in _fills) fill.color = name == _presenter.Picked ? Palette.Hover : Color.clear;
                _hovered();
            });
            _kit.Choices.Pin(row.transform, _presenter.IsFavorite(setting), () => _presenter.ToggleFavorite(setting));
            Label(row.transform, setting);
            _controls.Build(Control(row.transform), setting);
            MarkOf(row.transform, setting);
        }

        private void Label(Transform row, SettingSpec setting)
        {
            TextMeshProUGUI label = _w.Text(row, setting.Label, (_presenter.IsStaged(setting) ? TextStyle.Body.Colored(Palette.Gold) : TextStyle.Body));
            KitParts.Size(label.gameObject, LabelWidth, Sizes.Control).flexibleWidth = 0f;
        }

        private Transform Control(Transform row)
        {
            GameObject control = _w.Node("Control", row);
            KitParts.Grow(control, 0f);
            _w.Row(control, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            return control.transform;
        }

        private void MarkOf(Transform row, SettingSpec setting)
        {
            if (Marks.TryGetValue(_presenter.MarkOf(setting), out (string Word, Color Color) mark)) _kit.Tables.Badge(row, mark, MarksWidth);
            else KitParts.Size(_w.Node("Mark", row), MarksWidth, Sizes.Control);
        }

        private void Section(Transform list, string name) => _kit.Lists.Heading(list, new HeadingSpec(name));

        private void Note(Transform list, string text) => _kit.Frames.Empty(list, text);
    }
}
