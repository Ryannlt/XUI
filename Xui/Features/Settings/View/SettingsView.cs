using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Settings.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Settings.View
{
    // The Settings tab (mockup Mockups\XUI\settings.html): a top bar of search and two filter buttons, and the category pills with Favorites first.
    // The hovered setting's help sits on the right, and the Apply bar with Keep for at the bottom.
    // The list keeps its scroll through a redraw; hovering redraws only the help column.
    public sealed class SettingsView : ILayoutView
    {
        private const string ListName = "List";
        private const float HelpWidth = 320f;
        private const float KeepWidth = 280f;
        private const float HelpSpacing = 12f;

        private static readonly (SettingKeep Keep, string Label, string Help)[] KeepChoices =
        {
            (SettingKeep.Keep, "Persistent", "Stays through map changes until a restart, like the game's own set. A rotation whose config sets it still gets the config's value."),
            (SettingKeep.Rotation, "This rotation only", "Goes back to what it was when the next map loads."),
        };

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly SettingsPresenter _presenter;
        private readonly SettingsList _list;
        private readonly SettingsHelp _help;
        private readonly ScrollMemory _scrolls = new();
        private TextMeshProUGUI _waiting;
        private TextMeshProUGUI _applyLabel;

        public SettingsView(UiKit kit, SettingsPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
            _help = new SettingsHelp(kit, presenter);
            _list = new SettingsList(new SettingControls(kit, presenter), kit, (presenter, _help.Refresh));
            presenter.QuietlyStaged += RefreshCount;
        }

        public void Build(Transform body, PanelPage page)
        {
            _presenter.Show(page);
            _scrolls.Begin(page.Tab);
            Transform screen = _kit.Frames.Screen(body, "Settings");
            TopBar(screen);
            Middle(screen);
            StageBar(screen);
            _scrolls.Restore();
        }

        private void TopBar(Transform screen)
        {
            Transform bar = _kit.Frames.Bar(screen);
            _kit.Fields.Search(bar, new FieldSpec(_presenter.Search, "Find a setting, Enter"), _presenter.SetSearch);
            int fromConfig = _presenter.ConfigChangeCount();
            _kit.Choices.Segments(bar, new List<ButtonSpec>
            {
                new(fromConfig > 0 ? $"Changed by config  {fromConfig}" : "Changed by config", _presenter.ToggleConfigOnly, _presenter.ConfigOnly),
                new("Not default", _presenter.ToggleChangedOnly, _presenter.ChangedOnly),
            });
            if (!_presenter.Data.IsRead) _w.Text(bar, "Reading values...", TextStyle.SmallDim);
        }

        private void Middle(Transform screen)
        {
            Transform middle = _kit.Frames.Split(screen);
            GameObject list = _w.Node(ListName, middle);
            KitParts.Grow(list);
            ScrollRect scroll = _scrolls.Keep(ListName, _w.Scroll(list, 0f));
            _w.Column(scroll.content.gameObject, 0f, new RectOffset(0, 0, (int)Sizes.Gap, (int)Sizes.Gap));
            _list.Build(scroll.content);
            ScrollRect help = _kit.Frames.Column(middle, new ColumnSpec("Help", HelpWidth));
            help.content.GetComponent<VerticalLayoutGroup>().spacing = HelpSpacing;
            _help.Build(help.content);
        }

        private void StageBar(Transform screen)
        {
            var spec = new ApplySpec(WaitingText(), _presenter.StagedCount, (_presenter.Apply, _presenter.Revert));
            (_waiting, _applyLabel) = _kit.Frames.ApplyBar(screen, spec, KeepDropdown);
        }

        private void KeepDropdown(Transform bar)
        {
            var request = new PopupRequest
            {
                Current = KeyOf(_presenter.Keep), Width = KeepWidth, Height = Sizes.Segment,
                Picked = value => _presenter.SetKeep(value == KeyOf(SettingKeep.Keep) ? SettingKeep.Keep : SettingKeep.Rotation),
            };
            foreach ((SettingKeep keep, string label, string help) in KeepChoices) request.Choices.Add(new PanelChoice { Value = KeyOf(keep), Label = label, Description = help });
            _kit.Choices.Dropdown(bar, request);
        }

        // A slider staged a value without a rebuild, so the bar's words are brought up to date here.
        private void RefreshCount()
        {
            if (_waiting != null) _waiting.text = WaitingText();
            if (_applyLabel != null) _applyLabel.text = ApplySpec.LabelFor(_presenter.StagedCount);
        }

        private string WaitingText()
        {
            int count = _presenter.StagedCount;
            return count == 0 ? "No changes. Keep for" : $"{ApplySpec.Changes(count)} waiting. Keep for";
        }

        private static string KeyOf(SettingKeep keep) => keep == SettingKeep.Keep ? SetLine.KeepWord : SetLine.RotationWord;
    }
}
