using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Settings.Client;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Settings.View
{
    // Settings' Mods section: a pill per mod, a row per setting, the hovered one's help on the right, and one Apply for all of them.
    public sealed class ModSettingsView : IBarView
    {
        private const string ListName = "List";
        private const float HelpWidth = 320f;
        private const float HelpSpacing = 12f;
        private const float LabelWidth = 230f;
        private const float UnitWidth = 20f;
        private const float MarkWidth = 100f;
        private const int RowPad = 6;

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly PanelPresenter _panel;
        private readonly ModSettingsPresenter _presenter;
        private readonly OptionControls _controls;
        private readonly ScrollMemory _scrolls = new();
        private readonly List<(PanelEntry Entry, Image Fill, TextMeshProUGUI Label)> _rows = new();
        private Transform _help;
        private TextMeshProUGUI _waiting;
        private TextMeshProUGUI _applyLabel;

        public ModSettingsView(UiKit kit, PanelPresenter panel, ModSettingsPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _panel = panel;
            _presenter = presenter;
            _controls = new OptionControls(kit, panel);
            panel.ValueChanged += RefreshStaged;
        }

        public void BuildBar(Transform bar, PanelPage page) => _kit.Fields.Search(bar, new FieldSpec(_presenter.Search, "Find a setting, Enter"), _presenter.SetSearch);

        public void Build(Transform body, PanelPage page)
        {
            _presenter.Show(page);
            _rows.Clear();
            _scrolls.Begin(page.Tab + "/" + SharedPlaces.ModsSection);
            Transform screen = _kit.Frames.Screen(body, "ModSettings");
            Transform middle = _kit.Frames.Split(screen);
            BuildList(middle, page);
            ScrollRect help = _scrolls.Keep("Help", _kit.Frames.Column(middle, new ColumnSpec("Help", HelpWidth)));
            help.content.GetComponent<VerticalLayoutGroup>().spacing = HelpSpacing;
            _help = help.content;
            BuildHelp();
            (_waiting, _applyLabel) = _kit.Frames.ApplyBar(screen, new ApplySpec(_presenter.WaitingText, _presenter.StagedCount, (_panel.Apply, _panel.Revert)));
            _scrolls.Restore();
        }

        private void BuildList(Transform middle, PanelPage page)
        {
            GameObject list = _w.Node(ListName, middle);
            KitParts.Grow(list);
            ScrollRect scroll = _scrolls.Keep(ListName, _w.Scroll(list, 0f));
            _w.Column(scroll.content.gameObject, 0f, new RectOffset(0, 0, (int)Sizes.Gap, (int)Sizes.Gap));
            int shown = 0;
            foreach (PanelGroup group in page.Groups)
            {
                List<PanelEntry> settings = _presenter.Shown(group);
                if (settings.Count == 0) continue;

                shown++;
                Pill(scroll.content, group, settings);
            }
            if (shown == 0) _kit.Frames.Empty(scroll.content, "Nothing matches. Clear the search.");
        }

        private void Pill(Transform list, PanelGroup group, List<PanelEntry> settings)
        {
            bool open = _presenter.IsOpen(group);
            Color label = group.Entries.Exists(_presenter.IsStaged) ? Palette.Gold : Palette.Ink;
            _kit.Lists.GroupPill(list, new ButtonSpec(group.Name, () => _presenter.Toggle(group), open), label);
            if (!open) return;

            foreach (PanelEntry entry in settings) Row(list, entry);
            _kit.Lists.GroupEnd(list);
        }

        // Inset inside the pill's width, as the Server section's rows are.
        private void Row(Transform list, PanelEntry entry)
        {
            GameObject slot = _w.Node(EntryIndex.NameOf(entry), list);
            _w.Row(slot, 0f, new RectOffset((int)Sizes.RowInset, (int)Sizes.RowInset, 0, 0)).childControlHeight = true;
            GameObject row = _w.Node("Setting", slot.transform);
            KitParts.Grow(row, 0f).minHeight = Sizes.Control + Sizes.Gap;
            _w.Row(row, Sizes.Gap, new RectOffset(RowPad, RowPad, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            Image fill = _w.Box(row, entry == _presenter.Hovered ? Palette.Hover : Color.clear, Color.clear);
            KitParts.OnHover(row, () => Hover(entry));
            TextMeshProUGUI label = _w.Text(row.transform, entry.Label, TextStyle.Body.Colored(LabelColorOf(entry)));
            KitParts.Size(label.gameObject, LabelWidth, Sizes.Control).flexibleWidth = 0f;
            _rows.Add((entry, fill, label));
            Control(row.transform, entry);
            if (ModSettingsPresenter.IsChanged(entry)) _kit.Tables.Badge(row.transform, ("Changed", Palette.Dim), MarkWidth);
            else KitParts.Size(_w.Node("Mark", row.transform), MarkWidth, Sizes.Control);
        }

        private void Control(Transform row, PanelEntry entry)
        {
            PanelOption option = ModSettingsPresenter.OptionOf(entry);
            GameObject control = _w.Node("Control", row);
            KitParts.Grow(control, 0f);
            _w.Row(control, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            _controls.Build(new OptionContext(control.transform, _panel.PageOf(entry), entry, option));
            if (option.Unit.Length > 0) KitParts.Size(_w.Text(row, option.Unit, TextStyle.SmallDim).gameObject, UnitWidth, Sizes.Control);
        }

        private Color LabelColorOf(PanelEntry entry) => _presenter.IsStaged(entry) ? Palette.Gold : Palette.Ink;

        private void Hover(PanelEntry entry)
        {
            if (!_presenter.Hover(entry)) return;

            foreach ((PanelEntry other, Image fill, _) in _rows) fill.color = other == entry ? Palette.Hover : Color.clear;
            BuildHelp();
        }

        // A value changed without a redraw, so a slider keeps its thumb: the marks that follow it are brought up to date in place.
        private void RefreshStaged()
        {
            if (_waiting == null) return;

            _waiting.text = _presenter.WaitingText;
            _applyLabel.text = ApplySpec.LabelFor(_presenter.StagedCount);
            foreach ((PanelEntry entry, _, TextMeshProUGUI label) in _rows) label.color = LabelColorOf(entry);
            BuildHelp();
        }

        private void BuildHelp()
        {
            KitParts.Clear(_help);
            PanelEntry entry = _presenter.Hovered;
            if (entry == null) Intro();
            else About(entry);
        }

        private void Intro()
        {
            _w.Text(_help, SharedPlaces.ModsSection, TextStyle.Heading);
            _kit.Frames.Note(_help, "Settings from the mods on this server. Point at one to read what it does and where its value comes from.", TextStyle.Small);
            _kit.Frames.Callout(_help, "A change lasts until the map changes. Put the mod's line in the server config to keep it.", false);
        }

        private void About(PanelEntry entry)
        {
            _kit.Frames.Note(_help, entry.Label, TextStyle.Heading);
            if (entry.Help.Length > 0) _kit.Frames.Note(_help, entry.Help, TextStyle.Small);
            _kit.Frames.Facts(_help, _presenter.FactsOf(entry));
            if (entry.Lines.Count > 0) _kit.Frames.Callout(_help, "To keep what is set now, put this in the server config: " + string.Join("\n", entry.Lines), false);
            if (ModSettingsPresenter.IsChanged(entry)) _kit.Buttons.Press(_help, new ButtonSpec("Back to config", () => _presenter.BackToConfig(entry)));
        }
    }
}
