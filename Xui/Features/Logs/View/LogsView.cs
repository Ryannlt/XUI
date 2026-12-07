using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Logs.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Logs.View
{
    // The Logs tab (mockup Mockups\XUI\logs.html): a top bar of modes and Live, a bar of search, round and chips, then the mode's list.
    // It draws what the presenter holds and sends every click back to it; the list keeps its scroll through a redraw of the same mode.
    public sealed class LogsView : ILayoutView
    {
        private const float BarHeight = 54f;
        private const float FilterHeight = 46f;
        private const float SearchWidth = 270f;
        private const float RoundWidth = 220f;
        private const float ChipRowHeight = 40f;
        private const float ChipGap = 5f;
        private const float LivePadding = 20f;
        private const float DotSize = 10f;
        private const float Half = 0.5f;
        private const int BarPadding = 10;
        private const int FilterPadding = 6;

        private static readonly Dictionary<LogMode, string> Labels = new()
        {
            { LogMode.Kills, "Kills" }, { LogMode.Damage, "Damage" }, { LogMode.Chat, "Chat" }, { LogMode.Joins, "Joins" }, { LogMode.Admin, "Admin" },
            { LogMode.Rounds, "Rounds" }, { LogMode.Files, "Server files" }, { LogMode.Setup, "Setup" },
        };

        private readonly LogsKit _kit;
        private readonly Widgets _w;
        private readonly LogsPresenter _presenter;
        private readonly LogsRows _rows;
        private readonly LogsSetupView _setup;
        private readonly LogsFilesView _files;
        private ScrollRect _scroll;
        private LogMode _keptMode;

        public LogsView(Widgets widgets, Popup popup, LogsPresenter presenter)
        {
            _kit = new LogsKit(widgets, popup);
            _w = widgets;
            _presenter = presenter;
            _rows = new LogsRows(_kit, presenter);
            _setup = new LogsSetupView(_kit, presenter);
            _files = new LogsFilesView(_kit, presenter);
        }

        public void Build(Transform body, PanelPage page)
        {
            float kept = _scroll != null && _keptMode == _presenter.Mode ? _scroll.content.anchoredPosition.y : 0f;
            _presenter.Show(page);
            GameObject screen = _w.Node("Logs", body);
            Widgets.Size(screen, 0f, 0f).flexibleWidth = 1f;
            _w.Column(screen, 0f).childForceExpandHeight = false;
            Bar(screen.transform);
            _scroll = Content(screen.transform);
            _keptMode = _presenter.Mode;
            if (_scroll != null) _scroll.content.anchoredPosition = new Vector2(0f, kept);
        }

        private ScrollRect Content(Transform screen)
        {
            if (_presenter.Mode == LogMode.Setup) return _setup.Build(screen);
            if (_presenter.Mode == LogMode.Files) return _files.Build(screen);

            Filters(screen);
            return _rows.Build(screen);
        }

        private void Bar(Transform screen)
        {
            GameObject bar = _w.Node("Bar", screen);
            Widgets.Size(bar, 0f, BarHeight);
            bar.AddComponent<Image>().color = Palette.Rail;
            _w.Edge(bar.transform, Palette.Line, Side.Bottom);
            _w.Row(bar, LogsKit.Spacing, new RectOffset((int)Sizes.Pad, (int)(Sizes.Close + Sizes.Gap + Sizes.Group), BarPadding, BarPadding)).childAlignment = TextAnchor.MiddleLeft;
            var specs = new List<ButtonSpec>();
            foreach (LogMode mode in _presenter.Modes()) specs.Add(new ButtonSpec(Labels[mode], () => _presenter.SetMode(mode), _presenter.Mode == mode));
            _kit.Segments.Row(bar.transform, specs);
            LogsKit.Fit(_w.Node("Gap", bar.transform), 0f, 1f);
            if (_presenter.Mode != LogMode.Setup) Live(bar.transform);
        }

        private void Live(Transform bar)
        {
            string live = _presenter.IsLive ? "Live" : "Paused";
            GameObject toggle = _w.Node("Live", bar);
            _w.Clickable(toggle, Color.clear, _presenter.ToggleLive);
            _w.Row(toggle, Sizes.Gap, new RectOffset((int)(LivePadding * Half), (int)(LivePadding * Half), 0, 0)).childAlignment = TextAnchor.MiddleCenter;
            Dot(toggle.transform, _presenter.IsLive ? Palette.Ok : Palette.Faint);
            TextMeshProUGUI text = _w.Text(toggle.transform, live, _presenter.IsLive ? TextStyle.Small : TextStyle.SmallDim);
            float words = text.GetPreferredValues(live).x;
            Widgets.Size(text.gameObject, words, Segments.Height);
            // The hover box fits the dot and words, so it shows no dead space beside them.
            Widgets.Size(toggle, LivePadding + DotSize + Sizes.Gap + words, Segments.Height);
        }

        // The game's font has no round bullet, so the dot is a box rounded into a circle.
        private void Dot(Transform parent, Color color)
        {
            GameObject dot = _w.Node("Dot", parent);
            Widgets.Size(dot, DotSize, DotSize);
            Image fill = _w.Box(dot, color, Color.clear);
            fill.raycastTarget = false;
            fill.pixelsPerUnitMultiplier = Sizes.Corner / (DotSize * Half);
        }

        private void Filters(Transform screen)
        {
            GameObject bar = _kit.Line(screen, "Filters", FilterHeight, new RectOffset(LogsKit.Inset, LogsKit.Inset, FilterPadding, FilterPadding));
            _w.Edge(bar.transform, Palette.Line, Side.Bottom);
            TMP_InputField search = _w.Field(bar.transform, SearchHint(), _presenter.SetSearch);
            search.SetTextWithoutNotify(_presenter.Search);
            Widgets.Size(search.gameObject, SearchWidth, Segments.Height).flexibleWidth = 0f;
            if (_presenter.Mode != LogMode.Rounds) _kit.Dropdown(bar.transform, RoundWidth, RoundRequest());
            if (LogFilters.Chips.TryGetValue(_presenter.Mode, out (LogChip Chip, string Label)[] chips)) Chips(screen, chips);
        }

        private void Chips(Transform screen, (LogChip Chip, string Label)[] chips)
        {
            // The 1,100 window can't hold the search, the round and the chips on one line, so the chips get their own.
            // Chat has a chip per channel, so they are drawn small enough for all twelve to share that line (Ryan, 2026-12-02).
            GameObject row = _kit.Line(screen, "Chips", ChipRowHeight, new RectOffset(LogsKit.Inset, LogsKit.Inset, 0, 0));
            row.GetComponent<HorizontalLayoutGroup>().spacing = ChipGap;
            _w.Edge(row.transform, Palette.Line, Side.Bottom);
            foreach ((LogChip chip, string label) in chips)
            {
                if (chip != LogChip.ChatAdmin || _presenter.Data.May.AdminChat) _kit.Chip(row.transform, new ButtonSpec(label, () => _presenter.ToggleChip(chip), _presenter.Has(chip)));
            }
            _kit.Cell(row.transform, $"{_presenter.Shown().Count} of {_presenter.Data.Rows.Count} shown", 0f, TextStyle.SmallDim.Aligned(TextAlignmentOptions.MidlineRight));
        }

        // This round, the rounds still held, then XUI's day files.
        private PopupRequest RoundRequest()
        {
            LogsData data = _presenter.Data;
            var request = new PopupRequest { Current = data.Scope.Length == 0 ? "now" : data.Scope, Picked = _presenter.SetScope };
            request.Choices.Add(new PanelChoice { Value = "now", Label = "This round" });
            for (int i = data.Rounds.Count - 1; i >= 0; i--)
            {
                RoundSummary round = data.Rounds[i];
                if (round.Id != data.CurrentRound) request.Choices.Add(new PanelChoice { Value = round.Id.ToString(), Label = $"Round {round.Id}, {round.Map}" });
            }
            for (int i = 0; i < data.Days.Count; i++) request.Choices.Add(new PanelChoice { Value = data.Days[i], Label = i == 0 ? "Today, from disk" : $"{data.Days[i]}, from disk" });
            return request;
        }

        private string SearchHint() => _presenter.Mode switch
        {
            LogMode.Chat => "Search: player or words, Enter",
            LogMode.Admin => "Search: admin, player or command, Enter",
            _ => "Search: name, tag, id or AGS id, Enter",
        };
    }
}
