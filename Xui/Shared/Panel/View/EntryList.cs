using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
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
        private const string FavoritesName = "Favorites";

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly PanelPresenter _presenter;
        private bool _finding;
        private bool _pins;
        private bool _modsOnly;

        // Pins from every pill stand together there, so a mod's says whose it is.
        private bool _inFavorites;
        private PanelPlayer _target;

        public EntryList(UiKit kit, PanelPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
        }

        // A page of one group lists its entries without a header, since the header would only repeat the page's own tab.
        // On a page with the player finder, the Player commands only chip comes first and the command search leaves out what doesn't match.
        public void Build(Transform list, PanelPage page)
        {
            _finding = CommandFinder.Serves(page);
            _target = _finding ? _presenter.Target() : null;
            _pins = _presenter.HasFavorites(page);
            _modsOnly = _finding && _presenter.Finder.ModsOnly && page.Groups.Exists(_presenter.Book.IsMod);
            if (_finding) FilterChips(list, page);
            if (_finding && !page.Groups.Exists(Lists)) NoMatch(list);
            else if (page.Groups.Count == 1) Entries(list, page.Groups[0]);
            else Groups(list, page);
        }

        private void Groups(Transform list, PanelPage page)
        {
            if (_pins && !_modsOnly) Favorites(list, page);
            bool hasDivider = false;
            for (int g = 0; g < page.Groups.Count; g++)
            {
                if (!Lists(page.Groups[g])) continue;

                if (!hasDivider && _presenter.Book.IsMod(page.Groups[g]))
                {
                    _kit.Lists.Divider(list, SharedPlaces.ModsSection);
                    hasDivider = true;
                }
                Group(list, page.Groups[g], g);
            }
        }

        private bool Lists(PanelGroup group) => group.Entries.Exists(Lists) && (!_modsOnly || _presenter.Book.IsMod(group));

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
            _inFavorites = true;
            if (pinned.Entries.Count == 0) Note(list, "Pin a command with the star after its name to keep it here. Your pins stay on this computer.");
            else Entries(list, pinned);
            _inFavorites = false;
            _kit.Lists.GroupEnd(list);
        }

        private void Note(Transform list, string text)
        {
            GameObject note = _w.Node("Note", list);
            _w.Column(note, 0f, KitParts.Even(Sizes.Pad));
            _kit.Frames.Note(note.transform, text, TextStyle.SmallDim);
        }

        // Both off by default, so every command stays listed, Bot control included (Ryan, 2026-11-29); Mods is there only when a mod has commands.
        private void FilterChips(Transform list, PanelPage page)
        {
            GameObject row = _w.Node("Filter", list);
            _w.Row(row, 0f, new RectOffset((int)Sizes.PillInset, (int)Sizes.PillInset, 0, (int)Sizes.Gap)).childAlignment = TextAnchor.MiddleLeft;
            var chips = new List<ButtonSpec> { new(OnlyPlayers, _presenter.TogglePlayerCommandsOnly, _presenter.Finder.PlayerCommandsOnly) };
            if (page.Groups.Exists(_presenter.Book.IsMod)) chips.Add(new ButtonSpec(SharedPlaces.ModsSection, _presenter.ToggleModsOnly, _modsOnly));
            _kit.Choices.Chips(row.transform, chips, Sizes.ListColumn - Sizes.PillInset - Sizes.PillInset);
        }

        private void NoMatch(Transform list)
        {
            _kit.Frames.Empty(list, "No command matches. Clear the search, or turn off the chips above.");
        }

        private bool Lists(PanelEntry entry) => !_finding || _presenter.Finder.Lists(entry);

        // A group is a pill with its name on the left and the fold chevron on the right (Ryan, 2026-11-20).
        // While a command search is on, every group with a match is open.
        private void Group(Transform list, PanelGroup group, int index)
        {
            bool open = _presenter.OpenGroup() == index || (_finding && _presenter.Finder.Search.Length > 0);
            PillRow(list, (group.Name, index), open);
            if (!open) return;

            Entries(list, group);
            _kit.Lists.GroupEnd(list);
        }

        // A pill's name and the group number its click opens.
        private void PillRow(Transform list, (string Name, int Index) header, bool open)
        {
            string name = header.Name;
            int index = header.Index;
            _kit.Lists.GroupPill(list, new ButtonSpec(name, () => _presenter.ToggleGroup(index), open), Palette.Ink);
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

        // A row sits inside its group's pill (Lists.EntryRow); its label keeps its place from the list's edge.
        private void Row(Transform list, PanelEntry entry, int depth)
        {
            GameObject row = _kit.Lists.EntryRow(list, _presenter.IsPicked(entry), () => _presenter.Pick(entry));
            if (entry.Children.Count > 0) KitParts.OnLand(row, () => _presenter.Land(entry));
            float mark = MarkWidth(entry);
            float indent = EntryIndent + (depth + entry.Indent) * ChildIndent - (depth == 0 && mark > 0f ? mark + Sizes.Gap : 0f) - Sizes.RowInset;
            _w.Row(row, Sizes.Gap, new RectOffset((int)Mathf.Max(Sizes.Gap, indent), (int)Sizes.Pad, 0, 0));
            if (depth == 0 && entry.Kind == EntryKinds.Add) _w.Edge(row.transform, Palette.Line, Side.Bottom);
            Mark(row.transform, entry, mark);
            KitParts.Grow(_w.Text(row.transform, _presenter.LabelOf(entry), LabelStyle(entry, depth)).gameObject, Sizes.Row);
            if (_target != null && entry.Options.Exists(CommandFinder.Fills)) _w.Text(row.transform, _target.Name, TextStyle.SmallDim);
            else if (_inFavorites && _presenter.ModOf(entry).Length > 0) _w.Text(row.transform, _presenter.ModOf(entry), TextStyle.SmallDim);
            if (_pins && depth == 0) _kit.Choices.Pin(row.transform, _presenter.IsFavorite(entry), () => _presenter.ToggleFavorite(entry));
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
                _kit.Lists.FoldMark(row, width, _presenter.IsExpanded(entry));
                return;
            }
            bool isAdd = entry.Kind == EntryKinds.Add;
            TextMeshProUGUI text = _w.Text(row, isAdd ? AddMark : entry.Prefix, isAdd ? TextStyle.Body.Colored(Palette.Accent) : TextStyle.SmallDim);
            KitParts.Size(text.gameObject, width, Sizes.Row);
        }

        // A parent reads bold, a child in the smaller size, a "+" row Dim, and anything staged in Gold.
        private TextStyle LabelStyle(PanelEntry entry, int depth)
        {
            TextStyle style = depth > 0 ? TextStyle.Small : TextStyle.Body;
            if (entry.Kind == EntryKinds.Add) style = style.Colored(Palette.Dim);
            if (_presenter.IsStaged(entry) || _presenter.IsRenamed(entry)) style = style.Colored(Palette.Gold);
            return entry.Children.Count > 0 && depth == 0 ? style.Strong() : style;
        }
    }
}
