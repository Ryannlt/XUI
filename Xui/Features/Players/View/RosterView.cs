using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Players.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Players.View
{
    // The Players tab (mockup Mockups\XUI\players.html): a top bar of modes, search and layout, the chips, then one list, the two sides, the regiments or the unspawned.
    // It draws what the presenter holds and sends every click back to it; each list keeps its scroll through a redraw.
    public sealed class RosterView : ILayoutView
    {
        private const float ChipsWidth = 860f;
        private const float GroupPick = 180f;

        private static readonly (RosterMode Mode, string Label)[] Modes =
        {
            (RosterMode.Players, "Players"), (RosterMode.Regiments, "Regiments"), (RosterMode.Unspawned, "Unspawned"),
        };

        private static readonly (PlayerState Chip, string Label)[] Chips =
        {
            (PlayerState.Alive, "Alive"), (PlayerState.Dead, "Dead"), (PlayerState.Human, "Players"), (PlayerState.Bot, "Bots"),
        };

        private static readonly (RosterGrouping Grouping, string Label)[] Groupings =
        {
            (RosterGrouping.Side, "By side"), (RosterGrouping.Regiment, "By regiment"), (RosterGrouping.Class, "By class"), (RosterGrouping.None, "No groups"),
        };

        private readonly UiKit _kit;
        private readonly RosterPresenter _presenter;
        private readonly RosterRows _rows;
        private readonly ScrollMemory _scrolls = new();

        public RosterView(UiKit kit, RosterPresenter presenter)
        {
            _kit = kit;
            _presenter = presenter;
            _rows = new RosterRows(kit, presenter);
        }

        // The lists keep their place across modes, as each mode's list has its own name.
        public void Build(Transform body, PanelPage page)
        {
            _presenter.Show(page);
            _scrolls.Begin(page.Tab);
            Transform screen = _kit.Frames.Screen(body, "Players");
            Bar(screen);
            if (_presenter.Mode == RosterMode.Players) ChipRow(screen);
            Content(screen);
            _scrolls.Restore();
        }

        private void Bar(Transform screen)
        {
            Transform bar = _kit.Frames.Bar(screen, KitNames.ModeBar);
            var modes = new List<ButtonSpec>();
            foreach ((RosterMode mode, string label) in Modes) modes.Add(new ButtonSpec($"{label} {_presenter.CountIn(mode)}", () => _presenter.SetMode(mode), _presenter.Mode == mode));
            _kit.Choices.Segments(bar, modes);
            _kit.Fields.Text(bar, new FieldSpec(_presenter.Search, "Search: name, tag, class, side (french cav, 45e), Enter"), _presenter.SetSearch);
            if (_presenter.Mode != RosterMode.Players) return;

            _kit.Choices.Segments(bar, new List<ButtonSpec>
            {
                new("List", () => _presenter.SetSplit(false), !_presenter.Split), new("Split", () => _presenter.SetSplit(true), _presenter.Split),
            });
            if (!_presenter.Split) GroupDropdown(bar);
        }

        private void GroupDropdown(Transform bar)
        {
            var request = new PopupRequest { Picked = PickGrouping, Width = GroupPick, Height = Sizes.Segment };
            foreach ((RosterGrouping grouping, string label) in Groupings)
            {
                request.Choices.Add(new PanelChoice { Value = label, Label = label });
                if (grouping == _presenter.Grouping) request.Current = label;
            }
            _kit.Choices.Dropdown(bar, request);
        }

        private void PickGrouping(string label)
        {
            foreach ((RosterGrouping grouping, string name) in Groupings)
            {
                if (name == label) _presenter.SetGrouping(grouping);
            }
        }

        private void ChipRow(Transform screen)
        {
            var specs = new List<ButtonSpec>();
            foreach ((PlayerState chip, string label) in Chips) specs.Add(new ButtonSpec(label, () => _presenter.ToggleChip(chip), _presenter.Has(chip)));
            _kit.Frames.ChipBand(screen, specs, (ChipsWidth, $"{_presenter.Shown().Count} of {_presenter.CountIn(RosterMode.Players)} shown"));
        }

        private void Content(Transform screen)
        {
            if (_presenter.Mode == RosterMode.Regiments) Regiments(screen);
            else if (_presenter.Mode == RosterMode.Players && _presenter.Split) SplitLists(screen);
            else OneList(screen);
        }

        private void OneList(Transform screen)
        {
            List<RosterPlayer> shown = _presenter.Shown();
            Transform list = List(screen, "List", false);
            if (shown.Count == 0) _kit.Frames.Empty(list, EmptyText());
            foreach (RosterSection section in _presenter.Sections(shown, _presenter.Grouping)) _rows.Section(list, section, false);
        }

        private void SplitLists(Transform screen)
        {
            Transform columns = _kit.Frames.Split(screen);
            List<RosterPlayer> shown = _presenter.Shown();
            foreach (PlayerSide side in new[] { PlayerSide.Attacking, PlayerSide.Defending })
            {
                Transform list = List(columns, side.ToString(), true);
                foreach (RosterSection section in _presenter.Sections(shown.FindAll(p => p.Side == side), RosterGrouping.Side)) _rows.Section(list, section, true);
            }
        }

        private void Regiments(Transform screen)
        {
            Transform list = List(screen, "Regiments", false);
            List<RosterSection> regiments = _presenter.Regiments();
            if (regiments.Count == 0) _kit.Frames.Empty(list, EmptyText());
            foreach (RosterSection regiment in regiments) _rows.Regiment(list, regiment);
        }

        private string EmptyText()
        {
            if (_presenter.Data.Players.Count == 0) return "Nobody is on the server.";
            if (_presenter.Mode == RosterMode.Unspawned && _presenter.CountIn(RosterMode.Unspawned) == 0) return "Everyone has spawned.";
            return "No one matches. Clear the search or the chips.";
        }

        private Transform List(Transform parent, string name, bool compact)
        {
            Transform pane = _kit.Frames.Pane(parent, name);
            if (_presenter.Mode == RosterMode.Players) _rows.Header(pane, compact);
            return _scrolls.Keep(name, _kit.Frames.List(pane)).content;
        }
    }
}
