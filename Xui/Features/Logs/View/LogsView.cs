using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Logs.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Logs.View
{
    // The Logs tab (mockup Mockups\XUI\logs.html): a top bar of modes and Live, a band of search and round, the mode's chips, then the mode's list.
    // It draws what the presenter holds and sends every click back to it; the list keeps its scroll through a redraw of the same mode.
    public sealed class LogsView : ILayoutView
    {
        internal const float SearchWidth = 270f;
        private const float RoundWidth = 220f;
        private const float ChipsWidth = 860f;
        private const float LivePadding = 20f;
        private const float Half = 0.5f;

        private static readonly Dictionary<LogMode, string> Labels = new()
        {
            { LogMode.Kills, "Kills" }, { LogMode.Damage, "Damage" }, { LogMode.Chat, "Chat" }, { LogMode.Joins, "Joins" }, { LogMode.Admin, "Admin" },
            { LogMode.Rounds, "Rounds" }, { LogMode.Files, "Server files" }, { LogMode.Setup, "Setup" },
        };

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly LogsPresenter _presenter;
        private readonly LogsRows _rows;
        private readonly LogsSetupView _setup;
        private readonly LogsFilesView _files;
        private readonly ScrollMemory _scrolls = new();

        public LogsView(UiKit kit, LogsPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
            _rows = new LogsRows(kit, presenter);
            _setup = new LogsSetupView(kit, presenter);
            _files = new LogsFilesView(kit, presenter);
        }

        public void Build(Transform body, PanelPage page)
        {
            _presenter.Show(page);
            _scrolls.Begin(_presenter.Mode.ToString());
            Transform screen = _kit.Frames.Screen(body, "Logs");
            Bar(screen);
            ScrollRect scroll = Content(screen);
            if (scroll != null) _scrolls.Keep("List", scroll);
            _scrolls.Restore();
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
            Transform bar = _kit.Frames.Bar(screen, KitNames.ModeBar);
            var specs = new List<ButtonSpec>();
            foreach (LogMode mode in _presenter.Modes()) specs.Add(new ButtonSpec(Labels[mode], () => _presenter.SetMode(mode), _presenter.Mode == mode));
            _kit.Choices.Sections(bar, specs);
            _kit.Frames.Spacer(bar);
            if (_presenter.Mode != LogMode.Setup) Live(bar);
        }

        // A dot and the word: Live in Ok, or Paused; the word says which.
        private void Live(Transform bar)
        {
            string live = _presenter.IsLive ? "Live" : "Paused";
            GameObject toggle = _w.Node("Live", bar);
            _w.Clickable(toggle, Color.clear, _presenter.ToggleLive);
            _w.Row(toggle, Sizes.Gap, new RectOffset((int)(LivePadding * Half), (int)(LivePadding * Half), 0, 0)).childAlignment = TextAnchor.MiddleCenter;
            _w.Dot(toggle.transform, _presenter.IsLive ? Palette.Ok : Palette.Dim);
            float words = _w.Fitted(toggle.transform, live, (_presenter.IsLive ? TextStyle.Small : TextStyle.SmallDim, Sizes.Segment)).GetComponent<LayoutElement>().preferredWidth;
            // The hover box fits the dot and words, so it shows no dead space beside them.
            KitParts.Size(toggle, LivePadding + Sizes.Dot + Sizes.Gap + words, Sizes.Segment);
        }

        private void Filters(Transform screen)
        {
            Transform band = _kit.Frames.Band(screen, "Filters", Sizes.Band);
            _kit.Fields.Search(band, new FieldSpec(_presenter.Search, SearchHint(), SearchWidth), _presenter.SetSearch);
            if (_presenter.Mode != LogMode.Rounds) _kit.Choices.Dropdown(band, RoundRequest());
            if (LogFilters.Chips.TryGetValue(_presenter.Mode, out (LogChip Chip, string Label)[] chips)) Chips(screen, chips);
        }

        // The chips get a band of their own, wrapping onto a second line when they don't fit at 16 px (Ryan, 2026-12-09).
        private void Chips(Transform screen, (LogChip Chip, string Label)[] chips)
        {
            var specs = new List<ButtonSpec>();
            foreach ((LogChip chip, string label) in chips)
            {
                if (chip != LogChip.ChatAdmin || _presenter.Data.May.AdminChat) specs.Add(new ButtonSpec(label, () => _presenter.ToggleChip(chip), _presenter.Has(chip)));
            }
            _kit.Frames.ChipBand(screen, specs, (ChipsWidth, $"{_presenter.Shown().Count} of {_presenter.Data.Rows.Count} shown"));
        }

        // This round, the rounds still held, then XUI's day files.
        private PopupRequest RoundRequest()
        {
            LogsData data = _presenter.Data;
            var request = new PopupRequest { Current = data.Scope.Length == 0 ? "now" : data.Scope, Picked = _presenter.SetScope, Width = RoundWidth };
            request.Choices.Add(new PanelChoice { Value = "now", Label = "This round" });
            for (int i = data.Rounds.Count - 1; i >= 0; i--)
            {
                RoundSummary round = data.Rounds[i];
                if (round.Id != data.CurrentRound) request.Choices.Add(new PanelChoice { Value = round.Id.ToString(), Label = $"Round {round.Id}, {round.Map}" });
            }
            for (int i = 0; i < data.Days.Count; i++) request.Choices.Add(new PanelChoice { Value = data.Days[i], Label = i == 0 ? "Today" : data.Days[i] });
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
