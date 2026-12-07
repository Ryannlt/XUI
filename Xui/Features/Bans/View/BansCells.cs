using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Bans.View
{
    // A cell's text and width; width 0 grows to fill what the row has left.
    public readonly struct CellSpec
    {
        public CellSpec(string text, float width)
        {
            Text = text;
            Width = width;
        }

        public string Text { get; }
        public float Width { get; }
    }

    // The kit every part of the Bans tab draws with: the widgets, the popup and segments, and one-line rows of cells.
    public sealed class BansCells
    {
        public const float Spacing = 10f;
        public const int Inset = 16;
        private const string Gold = "#D9B365";

        public BansCells(Widgets widgets, Popup popup)
        {
            W = widgets;
            Popup = popup;
            Segments = new Segments(widgets);
        }

        public Widgets W { get; }

        public Popup Popup { get; }

        public Segments Segments { get; }

        public GameObject Line(Transform parent, string name, float height)
        {
            GameObject row = W.Node(name, parent);
            Widgets.Size(row, 0f, height);
            W.Row(row, Spacing, new RectOffset(Inset, Inset, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            return row;
        }

        public TextMeshProUGUI Cell(Transform row, CellSpec cell, TextStyle style)
        {
            TextMeshProUGUI text = W.Text(row, cell.Text, style);
            LayoutElement size = Widgets.Size(text.gameObject, cell.Width, Sizes.Row);
            if (cell.Width <= 0f) size.flexibleWidth = 1f;
            return text;
        }

        // A player's name with their regiment tag in Gold, read from the name the game gives ("[45e] Hal") without trusting its markup.
        public TextMeshProUGUI Name(Transform row, CellSpec cell)
        {
            TextMeshProUGUI text = Cell(row, new CellSpec(Tagged(cell.Text), cell.Width), TextStyle.Small);
            text.richText = true;
            return text;
        }

        public TextMeshProUGUI Note(Transform parent, string text, TextStyle style)
        {
            TextMeshProUGUI note = W.Paragraph(parent, text, style);
            note.richText = false;
            return note;
        }

        // The boxed "What they see" preview.
        public void Seen(Transform column, string title, string text)
        {
            GameObject box = W.Node("Seen", column);
            W.Box(box, Palette.Rail, Palette.Line);
            W.Column(box, Sizes.Gap, Widgets.Even(Sizes.Pad));
            Note(box.transform, title, TextStyle.SmallDim);
            Note(box.transform, text, TextStyle.Small);
        }

        // A dropdown face filling the control, showing the current choice's label, or "Pick one" until one is picked.
        public void Dropdown(Transform control, PopupRequest request)
        {
            GameObject face = W.Node("Dropdown", control);
            Widgets.Size(face, 0f, Sizes.Control).flexibleWidth = 1f;
            PanelChoice shown = request.Choices.Find(c => c.Value == request.Current);
            W.DropdownFace(face, () => Popup.Open((RectTransform)face.transform, request)).Show(shown?.Label ?? "Pick one", shown == null, null);
        }

        // A label and its control area, one control tall; the label in Gold while its value is staged.
        public Transform Labeled(Transform column, CellSpec label, bool staged)
        {
            GameObject row = W.Node(label.Text, column);
            Widgets.Size(row, 0f, Sizes.Control);
            W.Row(row, Spacing).childAlignment = TextAnchor.MiddleLeft;
            Cell(row.transform, label, staged ? TextStyle.Small.Colored(Palette.Gold) : TextStyle.SmallDim);
            GameObject control = W.Node("Control", row.transform);
            Widgets.Size(control, 0f, Sizes.Control).flexibleWidth = 1f;
            W.Row(control, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            return control.transform;
        }

        public static string Tagged(string name)
        {
            string trimmed = (name ?? string.Empty).Trim();
            int close = trimmed.StartsWith("[") ? trimmed.IndexOf(']') : -1;
            if (close < 0) return $"<noparse>{trimmed}</noparse>";

            return $"<color={Gold}><noparse>{trimmed.Substring(1, close - 1)}</noparse></color> <noparse>{trimmed.Substring(close + 1).Trim()}</noparse>";
        }
    }
}
