using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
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
        private const int GroupMark = 18;
        private const float MarkSlot = 16f;
        private const float PrefixSlot = 18f;
        private const float JoinedPrefixSlot = 24f;
        private const string AddMark = "+";

        private readonly Widgets _w;
        private readonly PanelPresenter _presenter;

        public EntryList(Widgets widgets, PanelPresenter presenter)
        {
            _w = widgets;
            _presenter = presenter;
        }

        // A page of one group lists its entries without a header, since the header would only repeat the page's own tab.
        public void Build(Transform list, PanelPage page)
        {
            if (page.Groups.Count == 1) Entries(list, page.Groups[0]);
            else for (int g = 0; g < page.Groups.Count; g++) Group(list, page.Groups[g], g);
        }

        private void Group(Transform list, PanelGroup group, int index)
        {
            bool open = _presenter.OpenGroup() == index;
            GameObject header = _w.Node("Group", list);
            Widgets.Size(header, 0f, Sizes.Row);
            header.AddComponent<Image>().color = open ? Palette.Raised : Color.clear;
            _w.Hoverable(header, () => _presenter.ToggleGroup(index));
            _w.Row(header, 0f, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, 0, 0));
            Widgets.Size(_w.Text(header.transform, open ? "-" : "+", TextStyle.Body.Colored(Palette.Faint)).gameObject, GroupMark, Sizes.Row);
            _w.Text(header.transform, group.Name, (open ? TextStyle.Body : TextStyle.BodyDim).Strong());
            if (open) Entries(list, group);
        }

        private void Entries(Transform list, PanelGroup group)
        {
            foreach (PanelEntry entry in AddsFirst(group.Entries)) Entry(list, entry, 0);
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

        private void Row(Transform list, PanelEntry entry, int depth)
        {
            GameObject row = _w.Node("Entry", list);
            Widgets.Size(row, 0f, Sizes.Row);
            _w.Clickable(row, _presenter.IsPicked(entry) ? Palette.AccentFill : Color.clear, () => _presenter.Pick(entry));
            float mark = MarkWidth(entry);
            float indent = EntryIndent + (depth + entry.Indent) * ChildIndent - (depth == 0 && mark > 0f ? mark + Sizes.Gap : 0f);
            _w.Row(row, Sizes.Gap, new RectOffset((int)Mathf.Max(Sizes.Gap, indent), (int)Sizes.Pad, 0, 0));
            if (depth == 0 && entry.Kind == EntryKinds.Add) _w.Edge(row.transform, Palette.Line, Side.Bottom);
            Mark(row.transform, entry, mark);
            Widgets.Size(_w.Text(row.transform, entry.Label, LabelStyle(entry, depth)).gameObject, 0f, Sizes.Row).flexibleWidth = 1f;
            _w.Text(row.transform, entry.Meta, TextStyle.SmallDim.Aligned(TextAlignmentOptions.MidlineRight));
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
