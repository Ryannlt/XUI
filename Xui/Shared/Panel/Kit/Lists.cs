using System;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    // A heading: its words, and a fold action with whether it is open, for a heading that folds what is under it.
    // A heading in a padded column takes no inset of its own; one in an edge-to-edge list is inset as the list's rows are.
    public readonly struct HeadingSpec
    {
        public HeadingSpec(string text, Action fold = null, bool open = true)
        {
            Text = text ?? string.Empty;
            Fold = fold;
            Open = open;
        }

        public string Text { get; }
        public Action Fold { get; }
        public bool Open { get; }
    }

    // A list column's parts: the group pills (xui-pill-groups), the rows under an open one, and section headings.
    // The pad knows each by its KitNames name, so every list on every tab folds and jumps the same way.
    public sealed class Lists
    {
        private const int PillArrowInset = 12;
        private const float FoldSlot = 16f;

        private readonly KitParts _p;

        public Lists(KitParts parts)
        {
            _p = parts;
        }

        // A pill with its name on the left and the fold chevron on the right, AccentFill while open (spec.Primary).
        // label is the name's color, Gold where something under it is staged; the pill comes back so a tick can go before the name.
        public Transform GroupPill(Transform list, ButtonSpec spec, Color label)
        {
            GameObject slot = _p.Node(KitNames.Group, list);
            KitParts.Size(slot, 0f, Sizes.PillRow + Sizes.PillGap);
            _p.Row(slot, 0f, new RectOffset((int)Sizes.PillInset, (int)Sizes.PillInset, 0, (int)Sizes.PillGap));
            GameObject pill = _p.Node(KitNames.Pill, slot.transform);
            KitParts.Grow(pill, Sizes.PillRow);
            _p.PillButton(pill, spec.Primary ? Palette.AccentFill : Palette.Raised, spec.Clicked);
            _p.Row(pill, Sizes.Gap, new RectOffset((int)Sizes.Pad, PillArrowInset, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            KitParts.Grow(_p.Text(pill.transform, spec.Label, TextStyle.Body.Strong().Colored(label)).gameObject, Sizes.PillRow);
            FoldMark(pill.transform, FoldSlot, spec.Primary);
            return pill.transform;
        }

        // The dropdown's chevron as a fold mark: pointing right while folded and down while open.
        public void FoldMark(Transform row, float width, bool open)
        {
            GameObject slot = _p.Node("Fold", row);
            KitParts.Size(slot, width, Sizes.Row);
            _p.Chevron(slot.transform, open);
        }

        // Closes an open group: a gap under its last row, so the next pill doesn't sit against it (Ryan, 2026-12-09).
        public void GroupEnd(Transform list) => KitParts.Size(_p.Node("GroupEnd", list), 0f, Sizes.Gap);

        // A row under a group: inset inside the pill's width, Raised while picked, with no edge mark (Ryan, 2026-12-09).
        // A picked row carries a Picked marker, so the pad never picks it again, which would fold its options away.
        // The caller fills the row it gets back (marks, label, pin) with its own row layout.
        public GameObject EntryRow(Transform list, bool picked, Action clicked)
        {
            GameObject slot = _p.Node(KitNames.Entry, list);
            KitParts.Size(slot, 0f, Sizes.Row);
            _p.Row(slot, 0f, new RectOffset((int)Sizes.RowInset, (int)Sizes.RowInset, 0, 0));
            GameObject row = _p.Node(KitNames.Row, slot.transform);
            KitParts.Grow(row, Sizes.Row);
            _p.Pickable(row, picked, clicked);
            return row;
        }

        // One look for every section heading: 28 tall, uppercase, Dim and bold; with a fold action it takes clicks and shows the chevron.
        // The caller may add an icon or swatch to the line it gets back, which sits after the chevron and before the words.
        public Transform Heading(Transform parent, HeadingSpec spec, IconSpec? icon = null) => Heading(_p.Node("Section", parent), spec, icon);

        // A heading between pills; named apart from a section, so the pad never takes it for the rows of the folded pill above it.
        public void Divider(Transform list, string text) => Heading(_p.Node(KitNames.Divider, list), new HeadingSpec(text), null);

        private Transform Heading(GameObject line, HeadingSpec spec, IconSpec? icon)
        {
            KitParts.Size(line, 0f, Sizes.Section);
            int inset = (int)HeadingInset(line.transform.parent, spec);
            _p.Row(line, Sizes.Gap, new RectOffset(inset, inset, 0, 0));
            if (spec.Fold != null)
            {
                _p.Clickable(line, Palette.Rail, spec.Fold);
                FoldMark(line.transform, FoldSlot, spec.Open);
            }
            if (icon.HasValue) _p.Icon(line.transform, icon.Value);
            KitParts.Grow(_p.Text(line.transform, spec.Text.ToUpperInvariant(), TextStyle.SmallDim.Strong()).gameObject, Sizes.Section);
            return line.transform;
        }

        // A folding heading has a fill, so its words sit Pad inside it; a plain one lines up with what its container holds: flush in a padded column, Pad in an edge-to-edge list.
        private static float HeadingInset(Transform parent, HeadingSpec spec)
        {
            if (spec.Fold != null) return Sizes.Pad;

            return KitParts.IsPadded(parent) ? 0f : Sizes.Pad;
        }
    }
}
