using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    // Every bar is the same height and leaves room for the X on its right, so tabs line up when switching between them.
    public sealed class Frames
    {
        private const float HalfOf = 0.5f;
        private const float BarSpacing = 8f;

        // A control is 40 tall and a bar 54, so a bar holds buttons, fields and dropdowns at their own height and the 34 segments centered.
        private static float BarPadding => (Sizes.Bar - Sizes.Control) * HalfOf;
        private const float EmptyPad = 24f;
        private const float FactLabel = 96f;
        private const float CalloutPad = 9f;

        private const float PairGap = 28f;
        private const int PerLine = 2;

        private readonly KitParts _p;
        private readonly Buttons _buttons;
        private readonly Choices _choices;

        public Frames(KitParts parts, Buttons buttons, Choices choices)
        {
            _p = parts;
            _buttons = buttons;
            _choices = choices;
        }

        public Transform Screen(Transform body, string name)
        {
            GameObject screen = _p.Node(name, body);
            KitParts.Grow(screen);
            _p.Column(screen, 0f).childForceExpandHeight = false;
            return screen.transform;
        }

        public Transform Split(Transform screen)
        {
            GameObject split = _p.Node("Split", screen);
            KitParts.Size(split, 0f, 0f).flexibleHeight = 1f;
            _p.Row(split, 0f).childForceExpandHeight = true;
            return split.transform;
        }

        // KitNames.ModeBar names the bar holding the tab's modes.
        public Transform Bar(Transform screen, string name = "Bar")
        {
            GameObject bar = _p.Node(name, screen);
            KitParts.Size(bar, 0f, Sizes.Bar);
            bar.AddComponent<Image>().color = Palette.Rail;
            _p.Edge(bar.transform, Palette.Line, Side.Bottom);
            var padding = new RectOffset((int)Sizes.Pad, (int)(Sizes.Close + Sizes.Gap + Sizes.Group), (int)BarPadding, (int)BarPadding);
            _p.Row(bar, BarSpacing, padding).childAlignment = TextAnchor.MiddleLeft;
            return bar.transform;
        }

        public Transform Band(Transform screen, string name, float height)
        {
            GameObject band = _p.Node(name, screen);
            KitParts.Size(band, 0f, height);
            _p.Edge(band.transform, Palette.Line, Side.Bottom);
            _p.Row(band, BarSpacing, KitParts.Sides(Sizes.Pad, Sizes.Gap)).childAlignment = TextAnchor.MiddleLeft;
            return band.transform;
        }

        public Flow ChipBand(Transform screen, IReadOnlyList<ButtonSpec> chips, (float Width, string Count) line) => ChipBand(screen, chips, (line.Width, line.Count, null));

        // extra adds one more item after the chips, such as Maps' mode filter, and wraps with them.
        public Flow ChipBand(Transform screen, IReadOnlyList<ButtonSpec> chips, (float Width, string Count, Func<Transform, GameObject> Extra) line)
        {
            Transform band = Band(screen, "Chips", 0f);
            Flow flow = _choices.Chips(band, chips, line.Width);
            if (line.Extra != null) flow.Add(line.Extra(flow.Box));
            KitParts.Size(band.gameObject, 0f, flow.Height + Sizes.Gap + Sizes.Gap);
            if (line.Count.Length > 0) KitParts.Grow(_p.Text(band, line.Count, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Right)).gameObject, Sizes.Control);
            return flow;
        }

        public Transform Pane(Transform split, string name)
        {
            GameObject pane = _p.Node(name, split);
            KitParts.Grow(pane).flexibleHeight = 1f;
            _p.Column(pane, 0f).childForceExpandHeight = false;
            return pane.transform;
        }

        public ScrollRect Form(Transform screen, string name)
        {
            GameObject area = _p.Node(name, screen);
            KitParts.Size(area, 0f, 0f).flexibleHeight = 1f;
            ScrollRect scroll = _p.Scroll(area, 0f);
            _p.Column(scroll.content.gameObject, Sizes.Gap, KitParts.Even(Sizes.Pad));
            return scroll;
        }

        // Takes what a bar or band has left, pushing what follows to its right end.
        public void Spacer(Transform bar) => KitParts.Grow(_p.Node("Spacer", bar), 1f);

        // The labels come back so a value staged without a redraw (a slider) can update them in place.
        public (TextMeshProUGUI Waiting, TextMeshProUGUI Apply) ApplyBar(Transform screen, ApplySpec spec, Action<Transform> extra = null)
        {
            GameObject bar = _p.Node("Apply", screen);
            KitParts.Size(bar, 0f, Sizes.Bar);
            _p.Edge(bar.transform, Palette.Line, Side.Top);
            _p.Row(bar, BarSpacing, KitParts.Sides(Sizes.Pad, BarPadding)).childAlignment = TextAnchor.MiddleLeft;
            TextMeshProUGUI waiting = _p.Text(bar.transform, spec.Waiting, TextStyle.SmallDim);
            KitParts.Size(waiting.gameObject, KitParts.WidthOf(waiting, spec.Waiting), Sizes.Control).flexibleWidth = 0f;
            extra?.Invoke(bar.transform);
            Spacer(bar.transform);
            Button apply = _buttons.Press(bar.transform, new ButtonSpec(spec.ApplyLabel, spec.Apply, true));
            _buttons.Press(bar.transform, new ButtonSpec("Revert", spec.Revert));
            return (waiting, apply.GetComponentInChildren<TextMeshProUGUI>());
        }

        // A scrolling column; every column after a Rail list column has a Line on its left.
        public ScrollRect Column(Transform columns, ColumnSpec spec)
        {
            GameObject node = _p.Node(spec.Name, columns);
            if (spec.Rail) node.AddComponent<Image>().color = Palette.Rail;
            else _p.Edge(node.transform, Palette.Line, Side.Left);
            LayoutElement size = KitParts.Size(node, spec.Width, 0f);
            size.flexibleHeight = 1f;
            if (spec.Width <= 0f) size.flexibleWidth = 1f;
            ScrollRect scroll = _p.Scroll(node, 0f);
            RectOffset padding = spec.Padded ? KitParts.Even(Sizes.Pad) : new RectOffset(0, 0, (int)Sizes.Gap, (int)Sizes.Gap);
            _p.Column(scroll.content.gameObject, spec.Padded ? Sizes.Gap : 0f, padding);
            return scroll;
        }

        public ScrollRect List(Transform screen, string name = "Scroll")
        {
            GameObject area = _p.Node(name, screen);
            KitParts.Size(area, 0f, 0f).flexibleHeight = 1f;
            ScrollRect scroll = _p.Scroll(area, 0f);
            _p.Column(scroll.content.gameObject, 0f);
            return scroll;
        }

        public Transform Labeled(Transform column, LabelSpec label)
        {
            GameObject row = _p.Node(label.Text, column);
            KitParts.Size(row, 0f, Sizes.Control);
            _p.Row(row, Sizes.Group).childAlignment = TextAnchor.MiddleLeft;
            TextMeshProUGUI text = _p.Text(row.transform, label.Text, TextStyle.Body.Colored(label.Staged ? Palette.Gold : Palette.Dim));
            KitParts.Size(text.gameObject, label.Width, Sizes.Control);
            GameObject control = _p.Node("Control", row.transform);
            KitParts.Grow(control, Sizes.Control);
            _p.Row(control, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            return control.transform;
        }

        // Two to a line; an odd one out takes the left half.
        // Each half takes an even share whatever it holds.
        public void Pairs(Transform column, IReadOnlyList<Action<Transform>> rows)
        {
            for (int i = 0; i < rows.Count; i += PerLine)
            {
                GameObject line = _p.Node("Pair", column);
                _p.Row(line, PairGap).childForceExpandHeight = false;
                rows[i](Half(line.transform));
                Transform right = Half(line.transform);
                if (i + 1 < rows.Count) rows[i + 1](right);
            }
        }

        private Transform Half(Transform line)
        {
            GameObject half = _p.Node("Half", line);
            KitParts.Share(half, 1f);
            _p.Column(half, 0f);
            return half.transform;
        }

        public Transform ButtonRow(Transform column)
        {
            GameObject row = _p.Node("Buttons", column);
            KitParts.Size(row, 0f, Sizes.Control);
            _p.Row(row, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            return row.transform;
        }

        public TextMeshProUGUI Title(Transform column, string text, TextStyle style)
        {
            TextMeshProUGUI title = _p.Text(column, text, style);
            KitParts.Size(title.gameObject, 0f, Sizes.Control);
            return title;
        }

        public Transform Inset(Transform screen, string name)
        {
            GameObject box = _p.Node(name, screen);
            _p.Column(box, Sizes.Gap, KitParts.Sides(Sizes.Pad, Sizes.Gap));
            return box.transform;
        }

        // Never read as markup.
        public TextMeshProUGUI Note(Transform parent, string text, TextStyle style) => _p.Paragraph(parent, text, style);

        public void Empty(Transform list, string text)
        {
            GameObject box = _p.Node("Empty", list);
            _p.Column(box, 0f, KitParts.Sides(Sizes.Pad, EmptyPad));
            Note(box.transform, text, TextStyle.BodyDim);
        }

        // A line under an open pill with nothing in it, as close as a row would be.
        public void PillNote(Transform list, string text)
        {
            GameObject box = _p.Node("Note", list);
            _p.Column(box, 0f, KitParts.Sides(Sizes.RowInset, Sizes.Gap));
            Note(box.transform, text, TextStyle.SmallDim);
        }

        public void Facts(Transform column, IReadOnlyList<(string Key, string Value)> facts)
        {
            foreach ((string key, string value) in facts)
            {
                GameObject line = _p.Node("Fact", column);
                _p.Row(line, Sizes.Gap).childAlignment = TextAnchor.UpperLeft;
                KitParts.Size(_p.Text(line.transform, key, TextStyle.SmallDim).gameObject, FactLabel, 0f);
                KitParts.Grow(_p.Paragraph(line.transform, value, TextStyle.Small).gameObject);
            }
        }

        // strong is for what the player must know, as a config that wins.
        public void Callout(Transform column, string text, bool strong)
        {
            GameObject box = _p.Node("Callout", column);
            _p.Box(box, Color.clear, strong ? Palette.Dim : Palette.Line).raycastTarget = false;
            _p.Column(box, 0f, KitParts.Even(CalloutPad));
            Note(box.transform, text, strong ? TextStyle.Small : TextStyle.SmallDim);
        }

        public void Panel(Transform column, string title, string text)
        {
            GameObject box = _p.Node("Panel", column);
            _p.Box(box, Palette.Rail, Palette.Line);
            _p.Column(box, Sizes.Gap, KitParts.Even(Sizes.Pad));
            Note(box.transform, title, TextStyle.SmallDim);
            Note(box.transform, text, TextStyle.Small);
        }

        public void Status(Transform list, string text, ButtonSpec? action)
        {
            GameObject row = _p.Node("Status", list);
            _p.Row(row, Sizes.Gap, KitParts.Sides(Sizes.Pad, Sizes.Gap));
            _p.Edge(row.transform, Palette.Line, Side.Bottom);
            KitParts.Grow(_p.Paragraph(row.transform, text, TextStyle.Small.Colored(Palette.Ok)).gameObject);
            if (action.HasValue) _buttons.Press(row.transform, action.Value);
        }
    }
}
