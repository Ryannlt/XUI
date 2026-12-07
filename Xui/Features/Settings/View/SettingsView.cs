using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Settings.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Settings.View
{
    // The Settings tab (mockup Mockups\XUI\settings.html): a top bar of search and two filter buttons, and the category pills with Favorites first.
    // The hovered setting's help sits on the right, and the Apply bar with Keep for at the bottom.
    // The list keeps its scroll through a redraw; hovering redraws only the help column.
    public sealed class SettingsView : ILayoutView
    {
        private const float BarHeight = 54f;
        private const float StageHeight = 54f;
        private const float SearchWidth = 260f;
        private const float HelpWidth = 320f;
        private const float KeepWidth = 280f;
        private const int BarPadding = 10;
        private const float HelpSpacing = 12f;
        private const float BarSpacing = 8f;

        private static readonly (SettingKeep Keep, string Label, string Help)[] KeepChoices =
        {
            (SettingKeep.Keep, "Persistent", "Stays through map changes until a restart, like the game's own set. A rotation whose config sets it still gets the config's value."),
            (SettingKeep.Rotation, "This rotation only", "Goes back to what it was when the next map loads."),
        };

        private readonly Widgets _w;
        private readonly SettingsPresenter _presenter;
        private readonly Segments _segments;
        private readonly SettingControls _controls;
        private readonly SettingsList _list;
        private readonly SettingsHelp _help;
        private ScrollRect _scroll;
        private TextMeshProUGUI _waiting;
        private TextMeshProUGUI _applyLabel;

        public SettingsView(Widgets widgets, Popup popup, SettingsPresenter presenter)
        {
            _w = widgets;
            _presenter = presenter;
            _segments = new Segments(widgets);
            _help = new SettingsHelp(widgets, presenter);
            _controls = new SettingControls(widgets, popup, presenter);
            _list = new SettingsList(_controls, presenter, _help.Refresh);
            presenter.QuietlyStaged += RefreshCount;
        }

        public void Build(Transform body, PanelPage page)
        {
            float kept = _scroll != null ? _scroll.content.anchoredPosition.y : 0f;
            _presenter.Show(page);
            GameObject screen = _w.Node("Settings", body);
            Widgets.Size(screen, 0f, 0f).flexibleWidth = 1f;
            _w.Column(screen, 0f).childForceExpandHeight = false;
            TopBar(screen.transform);
            Middle(screen.transform);
            StageBar(screen.transform);
            _scroll.content.anchoredPosition = new Vector2(0f, kept);
        }

        private void TopBar(Transform screen)
        {
            GameObject bar = Line(screen, "Bar", (BarHeight, new RectOffset((int)Sizes.Pad, (int)(Sizes.Close + Sizes.Gap + Sizes.Group), BarPadding, BarPadding)));
            bar.AddComponent<Image>().color = Palette.Rail;
            _w.Edge(bar.transform, Palette.Line, Side.Bottom);
            TMP_InputField search = _w.Field(bar.transform, "Find a setting, Enter", _presenter.SetSearch);
            search.SetTextWithoutNotify(_presenter.Search);
            Widgets.Size(search.gameObject, SearchWidth, Segments.Height).flexibleWidth = 0f;
            int fromConfig = _presenter.ConfigChangeCount();
            _segments.Row(bar.transform, new List<ButtonSpec>
            {
                new(fromConfig > 0 ? $"Changed by config  {fromConfig}" : "Changed by config", _presenter.ToggleConfigOnly, _presenter.ConfigOnly),
                new("Not default", _presenter.ToggleChangedOnly, _presenter.ChangedOnly),
            });
            if (!_presenter.Data.IsRead) _w.Text(bar.transform, "Reading values...", TextStyle.SmallDim);
        }

        private void Middle(Transform screen)
        {
            GameObject middle = _w.Node("Middle", screen);
            Widgets.Size(middle, 0f, 0f).flexibleHeight = 1f;
            _w.Row(middle, 0f).childControlHeight = true;
            middle.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            GameObject list = _w.Node("List", middle.transform);
            Widgets.Size(list, 0f, 0f).flexibleWidth = 1f;
            _scroll = _w.Scroll(list, 0f);
            _w.Column(_scroll.content.gameObject, 0f, new RectOffset(0, 0, (int)Sizes.Gap, (int)Sizes.Gap));
            _list.Build(_scroll.content);
            GameObject help = _w.Node("Help", middle.transform);
            Widgets.Size(help, HelpWidth, 0f);
            _w.Edge(help.transform, Palette.Line, Side.Left);
            ScrollRect helpScroll = _w.Scroll(help, 0f);
            _w.Column(helpScroll.content.gameObject, HelpSpacing, Widgets.Even(Sizes.Pad));
            _help.Build(helpScroll.content);
        }

        private void StageBar(Transform screen)
        {
            GameObject bar = Line(screen, "Apply", (StageHeight, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, BarPadding, BarPadding)));
            _w.Edge(bar.transform, Palette.Line, Side.Top);
            _waiting = _w.Text(bar.transform, WaitingText(), TextStyle.SmallDim);
            Widgets.Size(_waiting.gameObject, 0f, Segments.Height).flexibleWidth = 0f;
            _waiting.GetComponent<LayoutElement>().preferredWidth = _waiting.GetPreferredValues(WaitingText()).x;
            KeepDropdown(bar.transform);
            Widgets.Size(_w.Node("Gap", bar.transform), 0f, 1f).flexibleWidth = 1f;
            Button apply = _w.Press(bar.transform, new ButtonSpec(ApplyText(), _presenter.Apply, true));
            _applyLabel = apply.GetComponentInChildren<TextMeshProUGUI>();
            _w.Press(bar.transform, new ButtonSpec("Revert", _presenter.Revert));
        }

        private void KeepDropdown(Transform bar)
        {
            var request = new PopupRequest { Current = KeyOf(_presenter.Keep), Picked = value => _presenter.SetKeep(value == KeyOf(SettingKeep.Keep) ? SettingKeep.Keep : SettingKeep.Rotation) };
            foreach ((SettingKeep keep, string label, string help) in KeepChoices) request.Choices.Add(new PanelChoice { Value = KeyOf(keep), Label = label, Description = help });
            _controls.Dropdown(bar, (KeepWidth, Segments.Height), request);
        }

        // A slider staged a value without a rebuild, so the bar's words are brought up to date here.
        private void RefreshCount()
        {
            if (_waiting != null) _waiting.text = WaitingText();
            if (_applyLabel != null) _applyLabel.text = ApplyText();
        }

        private string WaitingText()
        {
            int count = _presenter.StagedCount;
            return count == 0 ? "No changes. Keep for" : $"{count} change{(count == 1 ? string.Empty : "s")} waiting. Keep for";
        }

        private string ApplyText() => _presenter.StagedCount == 0 ? "Apply" : $"Apply {_presenter.StagedCount}";

        private static string KeyOf(SettingKeep keep) => keep == SettingKeep.Keep ? SetLine.KeepWord : SetLine.RotationWord;

        // A bar across the tab: its height, and the room inside its edges.
        private GameObject Line(Transform parent, string name, (float Height, RectOffset Padding) shape)
        {
            GameObject row = _w.Node(name, parent);
            Widgets.Size(row, 0f, shape.Height);
            _w.Row(row, BarSpacing, shape.Padding).childAlignment = TextAnchor.MiddleLeft;
            return row;
        }
    }
}
