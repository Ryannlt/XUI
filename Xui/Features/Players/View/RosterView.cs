using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Players.Client;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Players.View
{
    // The Players tab (mockup Mockups\XUI\players.html): a top bar of modes, search and layout, the chips, then one list, the two sides, the regiments or the unspawned.
    // It draws what the presenter holds and sends every click back to it; each list keeps its scroll through a redraw.
    public sealed class RosterView : ILayoutView
    {
        private const float BarHeight = 54f;
        private const float ChipsHeight = 40f;
        private const float ToggleHeight = 34f;
        private const float ChipHeight = 26f;
        private const float GroupPick = 180f;
        // Both sides of a toggle's label.
        private const float TogglePadding = 24f;
        private const float Spacing = 8f;
        private const int BarPadding = 10;
        private const float SegmentGap = 2f;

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

        private readonly Widgets _w;
        private readonly Popup _popup;
        private readonly RosterPresenter _presenter;
        private readonly RosterRows _rows;
        private readonly Dictionary<string, ScrollRect> _scrolls = new();

        public RosterView(Widgets widgets, Popup popup, RosterPresenter presenter)
        {
            _w = widgets;
            _popup = popup;
            _presenter = presenter;
            _rows = new RosterRows(widgets, presenter);
        }

        public void Build(Transform body, PanelPage page)
        {
            Dictionary<string, float> kept = KeptScroll();
            _presenter.Show(page);
            GameObject screen = _w.Node("Players", body);
            Widgets.Size(screen, 0f, 0f).flexibleWidth = 1f;
            _w.Column(screen, 0f).childForceExpandHeight = false;
            Bar(screen.transform);
            if (_presenter.Mode == RosterMode.Players) ChipRow(screen.transform);
            Content(screen.transform);
            Restore(kept);
        }

        private void Bar(Transform screen)
        {
            GameObject bar = _w.Node("Bar", screen);
            Widgets.Size(bar, 0f, BarHeight);
            bar.AddComponent<Image>().color = Palette.Rail;
            _w.Edge(bar.transform, Palette.Line, Side.Bottom);
            _w.Row(bar, Spacing, new RectOffset((int)Sizes.Pad, (int)(Sizes.Close + Spacing + Sizes.Group), BarPadding, BarPadding)).childAlignment = TextAnchor.MiddleLeft;
            var modes = new List<ButtonSpec>();
            foreach ((RosterMode mode, string label) in Modes) modes.Add(new ButtonSpec($"{label} {_presenter.CountIn(mode)}", () => _presenter.SetMode(mode), _presenter.Mode == mode));
            Segments(bar.transform, modes);
            TMP_InputField search = _w.Field(bar.transform, "Search: name, tag, class, side (french cav, 45e), Enter", _presenter.SetSearch);
            search.text = _presenter.Search;
            if (_presenter.Mode != RosterMode.Players) return;

            Segments(bar.transform, new List<ButtonSpec>
            {
                new("List", () => _presenter.SetSplit(false), !_presenter.Split), new("Split", () => _presenter.SetSplit(true), _presenter.Split),
            });
            if (!_presenter.Split) GroupDropdown(bar.transform);
        }

        private void GroupDropdown(Transform bar)
        {
            GameObject face = _w.Node("Grouping", bar);
            Widgets.Size(face, GroupPick, ToggleHeight);
            var choices = new List<PanelChoice>();
            string current = string.Empty;
            foreach ((RosterGrouping grouping, string label) in Groupings)
            {
                choices.Add(new PanelChoice { Value = label, Label = label });
                if (grouping == _presenter.Grouping) current = label;
            }
            var request = new PopupRequest { Choices = choices, Current = current, Picked = PickGrouping };
            _w.DropdownFace(face, () => _popup.Open((RectTransform)face.transform, request)).Show(current, false, null);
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
            GameObject row = _w.Node("Chips", screen);
            Widgets.Size(row, 0f, ChipsHeight);
            _w.Edge(row.transform, Palette.Line, Side.Bottom);
            _w.Row(row, Spacing, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            foreach ((PlayerState chip, string label) in Chips) _w.Chip(row.transform, new ButtonSpec(label, () => _presenter.ToggleChip(chip), _presenter.Has(chip)), ChipHeight);
            string count = $"{_presenter.Shown().Count} of {_presenter.CountIn(RosterMode.Players)} shown";
            TextMeshProUGUI shown = _w.Text(row.transform, count, TextStyle.SmallDim.Aligned(TextAlignmentOptions.MidlineRight));
            Widgets.Size(shown.gameObject, 0f, ChipsHeight).flexibleWidth = 1f;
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
            if (shown.Count == 0) Note(list, EmptyText());
            foreach (RosterSection section in _presenter.Sections(shown, _presenter.Grouping)) _rows.Section(list, section, false);
        }

        private void SplitLists(Transform screen)
        {
            GameObject columns = _w.Node("Sides", screen);
            Widgets.Size(columns, 0f, 0f).flexibleHeight = 1f;
            _w.Row(columns, 0f).childForceExpandHeight = true;
            List<RosterPlayer> shown = _presenter.Shown();
            foreach (PlayerSide side in new[] { PlayerSide.Attacking, PlayerSide.Defending })
            {
                Transform list = List(columns.transform, side.ToString(), true);
                foreach (RosterSection section in _presenter.Sections(shown.FindAll(p => p.Side == side), RosterGrouping.Side)) _rows.Section(list, section, true);
            }
        }

        private void Regiments(Transform screen)
        {
            Transform list = List(screen, "Regiments", false);
            List<RosterSection> regiments = _presenter.Regiments();
            if (regiments.Count == 0) Note(list, EmptyText());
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
            GameObject box = _w.Node(name, parent);
            LayoutElement size = Widgets.Size(box, 0f, 0f);
            size.flexibleWidth = 1f;
            size.flexibleHeight = 1f;
            _w.Column(box, 0f).childForceExpandHeight = false;
            if (_presenter.Mode == RosterMode.Players) _rows.Header(box.transform, compact);
            GameObject area = _w.Node("Scroll", box.transform);
            Widgets.Size(area, 0f, 0f).flexibleHeight = 1f;
            ScrollRect scroll = _w.Scroll(area, 0f);
            _scrolls[name] = scroll;
            _w.Column(scroll.content.gameObject, 0f);
            return scroll.content;
        }

        // Buttons joined edge to edge, rounded only on the outer ends, the one that is on underlined in Accent.
        private void Segments(Transform parent, List<ButtonSpec> specs)
        {
            GameObject group = _w.Node("Segments", parent);
            _w.Row(group, SegmentGap).childAlignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < specs.Count; i++) Segment(group.transform, specs[i], Ends(i, specs.Count));
        }

        private static Corners Ends(int index, int count) =>
            (index == 0 ? Corners.TopLeft | Corners.BottomLeft : Corners.None) | (index == count - 1 ? Corners.TopRight | Corners.BottomRight : Corners.None);

        private void Segment(Transform group, ButtonSpec spec, Corners corners)
        {
            GameObject node = _w.Node("Segment", group);
            TextMeshProUGUI text = _w.Text(node.transform, spec.Label, (spec.Primary ? TextStyle.Small : TextStyle.SmallDim).Aligned(TextAlignmentOptions.Center));
            Widgets.Stretch(text.rectTransform, 0f);
            Widgets.Size(node, text.GetPreferredValues(spec.Label).x + TogglePadding, ToggleHeight);
            _w.Clickable(node, spec.Primary ? Palette.AccentFill : Palette.Raised, spec.Clicked);
            _w.Round(node, corners);
            if (spec.Primary) Underline(node.transform);
        }

        private void Underline(Transform segment)
        {
            GameObject line = _w.Node("Underline", segment);
            line.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)line.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.right;
            rect.pivot = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, Sizes.Underline);
            rect.anchoredPosition = Vector2.zero;
            Image image = line.AddComponent<Image>();
            image.color = Palette.Accent;
            image.raycastTarget = false;
        }

        private void Note(Transform list, string text) => _w.Paragraph(list, text, TextStyle.SmallDim);

        private Dictionary<string, float> KeptScroll()
        {
            var kept = new Dictionary<string, float>();
            foreach (KeyValuePair<string, ScrollRect> list in _scrolls)
            {
                if (list.Value != null) kept[list.Key] = list.Value.content.anchoredPosition.y;
            }
            return kept;
        }

        private void Restore(Dictionary<string, float> kept)
        {
            foreach (KeyValuePair<string, float> list in kept)
            {
                if (_scrolls.TryGetValue(list.Key, out ScrollRect scroll)) scroll.content.anchoredPosition = new Vector2(0f, list.Value);
            }
        }
    }
}
