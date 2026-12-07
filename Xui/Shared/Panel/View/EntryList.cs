using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // The list column's accordion, as the nested mockup draws it: groups, their entries, and an open parent's children indented under it.
    // A top-level row's mark (fold, "+" or number) hangs in the indent, so every top-level label starts on one line.
    public sealed class EntryList
    {
        private const int EntryIndent = 28;
        private const int ChildIndent = 18;
        private const float MarkSlot = 16f;
        private const float PrefixSlot = 18f;
        private const float JoinedPrefixSlot = 24f;
        private const string AddMark = "+";
        private const string OnlyPlayers = "Player commands only";
        private const float ChipHeight = 26f;
        private const string FavoritesName = "Favorites";

        private readonly Widgets _w;
        private readonly PanelPresenter _presenter;
        private bool _finding;
        private bool _pins;
        private PanelPlayer _target;

        public EntryList(Widgets widgets, PanelPresenter presenter)
        {
            _w = widgets;
            _presenter = presenter;
        }

        // A page of one group lists its entries without a header, since the header would only repeat the page's own tab.
        // On a page with the player finder, the Player commands only chip comes first and the command search leaves out what doesn't match.
        public void Build(Transform list, PanelPage page)
        {
            _finding = CommandFinder.Serves(page);
            _target = _finding ? _presenter.Target() : null;
            _pins = _presenter.HasFavorites(page);
            if (_finding) FilterChip(list);
            if (_finding && !page.Groups.Exists(g => g.Entries.Exists(_presenter.Finder.Lists))) NoMatch(list);
            else if (page.Groups.Count == 1) Entries(list, page.Groups[0]);
            else Groups(list, page);
        }

        private void Groups(Transform list, PanelPage page)
        {
            if (_pins) Favorites(list, page);
            for (int g = 0; g < page.Groups.Count; g++) Group(list, page.Groups[g], g);
        }

        // The pinned commands from every group, in a pill of their own at the top (Ryan, 2026-12-03).
        private void Favorites(Transform list, PanelPage page)
        {
            var pinned = new PanelGroup { Name = FavoritesName };
            foreach (PanelGroup group in page.Groups) pinned.Entries.AddRange(group.Entries.FindAll(e => _presenter.IsFavorite(e) && Lists(e)));
            bool searching = _finding && _presenter.Finder.Search.Length > 0;
            if (searching && pinned.Entries.Count == 0) return;

            bool open = _presenter.OpenGroup() == PanelPresenter.FavoritesGroup || searching;
            PillRow(list, (FavoritesName, PanelPresenter.FavoritesGroup), open);
            if (!open) return;
            if (pinned.Entries.Count == 0) Note(list, "Pin a command with the star after its name to keep it here. Your pins stay on this computer.");
            else Entries(list, pinned);
        }

        private void Note(Transform list, string text)
        {
            GameObject note = _w.Node("Note", list);
            _w.Column(note, 0f, Widgets.Even(Sizes.Pad));
            _w.Paragraph(note.transform, text, TextStyle.SmallDim);
        }

        // Off by default, so every command stays listed, Bot control included (Ryan, 2026-11-29).
        private void FilterChip(Transform list)
        {
            GameObject row = _w.Node("Filter", list);
            _w.Row(row, 0f, new RectOffset((int)Sizes.PillInset, (int)Sizes.PillInset, 0, (int)Sizes.Gap)).childAlignment = TextAnchor.MiddleLeft;
            _w.Chip(row.transform, new ButtonSpec(OnlyPlayers, _presenter.TogglePlayerCommandsOnly, _presenter.Finder.PlayerCommandsOnly), ChipHeight);
        }

        private void NoMatch(Transform list)
        {
            GameObject note = _w.Node("Note", list);
            _w.Column(note, 0f, Widgets.Even(Sizes.Pad));
            _w.Paragraph(note.transform, "No command matches. Clear the search, or turn off Player commands only.", TextStyle.BodyDim);
        }

        private bool Lists(PanelEntry entry) => !_finding || _presenter.Finder.Lists(entry);

        // A group is a pill with its name on the left and the fold chevron on the right (Ryan, 2026-11-20).
        // While a command search is on, every group with a match is open.
        private void Group(Transform list, PanelGroup group, int index)
        {
            if (!group.Entries.Exists(Lists)) return;

            bool open = _presenter.OpenGroup() == index || (_finding && _presenter.Finder.Search.Length > 0);
            PillRow(list, (group.Name, index), open);
            if (open) Entries(list, group);
        }

        // A pill's name and the group number its click opens.
        private void PillRow(Transform list, (string Name, int Index) header, bool open)
        {
            string name = header.Name;
            int index = header.Index;
            _w.GroupPill(list, new ButtonSpec(name, () => _presenter.ToggleGroup(index), open), Palette.Ink);
        }

        private void Entries(Transform list, PanelGroup group)
        {
            foreach (PanelEntry entry in AddsFirst(group.Entries.FindAll(Lists))) Entry(list, entry, 0);
        }

        // A "+" row at the top level sits first, as the mockup's New program does.
        private static List<PanelEntry> AddsFirst(List<PanelEntry> entries)
        {
            List<PanelEntry> ordered = entries.FindAll(e => e.Kind == EntryKinds.Add);
            ordered.AddRange(entries.FindAll(e => e.Kind != EntryKinds.Add));
            return ordered;
        }

        private void Entry(Transform list, PanelEntry entry, int depth)
        {
            Row(list, entry, depth);
            if (entry.Children.Count == 0 || !_presenter.IsExpanded(entry)) return;

            foreach (PanelEntry child in entry.Children) Entry(list, child, depth + 1);
        }

        // A row sits inside the same side margins as the pills, so a picked row lines up with its group; its label keeps its place from the list's edge.
        private void Row(Transform list, PanelEntry entry, int depth)
        {
            GameObject slot = _w.Node("Entry", list);
            Widgets.Size(slot, 0f, Sizes.Row);
            _w.Row(slot, 0f, new RectOffset((int)Sizes.PillInset, (int)Sizes.PillInset, 0, 0));
            GameObject row = _w.Node("Row", slot.transform);
            Widgets.Size(row, 0f, Sizes.Row).flexibleWidth = 1f;
            _w.Clickable(row, _presenter.IsPicked(entry) ? Palette.AccentFill : Color.clear, () => _presenter.Pick(entry));
            float mark = MarkWidth(entry);
            float indent = EntryIndent + (depth + entry.Indent) * ChildIndent - (depth == 0 && mark > 0f ? mark + Sizes.Gap : 0f) - Sizes.PillInset;
            _w.Row(row, Sizes.Gap, new RectOffset((int)Mathf.Max(Sizes.Gap, indent), (int)Sizes.Pad, 0, 0));
            if (depth == 0 && entry.Kind == EntryKinds.Add) _w.Edge(row.transform, Palette.Line, Side.Bottom);
            Mark(row.transform, entry, mark);
            Widgets.Size(_w.Text(row.transform, entry.Label, LabelStyle(entry, depth)).gameObject, 0f, Sizes.Row).flexibleWidth = 1f;
            if (_target != null && entry.Options.Exists(CommandFinder.Fills)) _w.Text(row.transform, _target.Name, TextStyle.SmallDim);
            if (_pins && depth == 0) _w.Pin(row.transform, _presenter.IsFavorite(entry), () => _presenter.ToggleFavorite(entry));
        }

        private float MarkWidth(PanelEntry entry)
        {
            if (entry.Kind == EntryKinds.Add || entry.Children.Count > 0) return MarkSlot;
            if (entry.Prefix.Length == 0) return 0f;
            return entry.Indent > 0 ? JoinedPrefixSlot : PrefixSlot;
        }

        private void Mark(Transform row, PanelEntry entry, float width)
        {
            if (width <= 0f) return;

            if (entry.Children.Count > 0 && entry.Kind != EntryKinds.Add)
            {
                _w.FoldMark(row, width, _presenter.IsExpanded(entry));
                return;
            }
            bool isAdd = entry.Kind == EntryKinds.Add;
            TextMeshProUGUI text = _w.Text(row, isAdd ? AddMark : entry.Prefix, isAdd ? TextStyle.Body.Colored(Palette.Accent) : TextStyle.SmallDim);
            Widgets.Size(text.gameObject, width, Sizes.Row);
        }

        // A parent reads bold, a child in the smaller size, a "+" row Dim, and anything staged in Gold.
        private TextStyle LabelStyle(PanelEntry entry, int depth)
        {
            TextStyle style = depth > 0 ? TextStyle.Small : TextStyle.Body;
            if (entry.Kind == EntryKinds.Add) style = style.Colored(Palette.Dim);
            if (_presenter.IsStaged(entry)) style = style.Colored(Palette.Gold);
            return entry.Children.Count > 0 && depth == 0 ? style.Strong() : style;
        }
    }
}
