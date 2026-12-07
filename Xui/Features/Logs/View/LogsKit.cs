using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.View;

namespace Xui.Features.Logs.View
{
    // What every part of the Logs tab draws with: one-line rows of cells, names with their tag in Gold, and the compact buttons of the Players tab's dropdown.
    public sealed class LogsKit
    {
        public const float Spacing = 10f;
        public const int Inset = 16;
        public const float SmallHeight = 28f;
        public const float RowButtonHeight = 22f;
        private const float SmallPadding = 20f;
        private const float ChipText = 14f;
        private const float ChipPadding = 14f;
        private const float ChipHeight = 24f;
        private const string Gold = "#D9B365";
        private const string Dim = "#9A8F96";

        public LogsKit(Widgets widgets, Popup popup)
        {
            W = widgets;
            Popup = popup;
            Segments = new Segments(widgets);
        }

        public Widgets W { get; }

        public Popup Popup { get; }

        public Segments Segments { get; }

        public GameObject Line(Transform parent, string name, float height, RectOffset padding = null)
        {
            GameObject row = W.Node(name, parent);
            Widgets.Size(row, 0f, height);
            W.Row(row, Spacing, padding ?? new RectOffset(Inset, Inset, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            return row;
        }

        // width 0 grows with the given weight; any other width is fixed.
        public TextMeshProUGUI Cell(Transform row, string text, float width, TextStyle style, float weight = 1f)
        {
            TextMeshProUGUI cell = W.Text(row, text, style);
            cell.richText = false;
            Fit(cell.gameObject, width, weight);
            return cell;
        }

        // A player's name with their regiment tag in Gold, read from the name the game gives ("[45e] Hal") without trusting its markup.
        public TextMeshProUGUI Name(Transform row, LogPerson person, float width, TextAlignmentOptions align)
        {
            string bot = person.IsBot ? $" <color={Dim}>bot</color>" : string.Empty;
            TextMeshProUGUI cell = W.Text(row, Tagged(person.Name) + bot, TextStyle.Small.Aligned(align));
            cell.richText = true;
            Fit(cell.gameObject, width, 1f);
            return cell;
        }

        // A compact word button; Accent and dark while its confirm is armed.
        public float Button(Transform parent, string label, bool armed, Action clicked, float height = SmallHeight)
        {
            GameObject node = W.Node("Button", parent);
            TextStyle style = armed ? TextStyle.Small.Colored(Palette.OnAccent) : TextStyle.Small;
            TextMeshProUGUI text = W.Text(node.transform, label, style.Aligned(TextAlignmentOptions.Center));
            Widgets.Stretch(text.rectTransform, 0f);
            float width = text.GetPreferredValues(label).x + SmallPadding;
            Widgets.Size(node, width, height);
            W.Clickable(node, armed ? Palette.Accent : Palette.Window, clicked);
            return width;
        }

        // The Players tab's chip, smaller: 14 px words and a tight edge, so a whole row of chat channels fits one line.
        public void Chip(Transform parent, ButtonSpec spec)
        {
            GameObject node = W.Node("Chip", parent);
            var style = new TextStyle(ChipText, spec.Primary ? Palette.Ink : Palette.Dim, TextAlignmentOptions.Center);
            TextMeshProUGUI text = W.Text(node.transform, spec.Label, style);
            Widgets.Stretch(text.rectTransform, 0f);
            Widgets.Size(node, text.GetPreferredValues(spec.Label).x + ChipPadding, ChipHeight);
            W.Clickable(node, spec.Primary ? Palette.AccentFill : Palette.Raised, spec.Clicked);
        }

        public void Dropdown(Transform parent, float width, PopupRequest request)
        {
            GameObject face = W.Node("Dropdown", parent);
            Widgets.Size(face, width, Segments.Height);
            Shared.Panel.Protocol.PanelChoice shown = request.Choices.Find(c => c.Value == request.Current);
            W.DropdownFace(face, () => Popup.Open((RectTransform)face.transform, request)).Show(shown?.Label ?? request.Current, false, null);
        }

        public TextMeshProUGUI Note(Transform parent, string text, TextStyle style)
        {
            TextMeshProUGUI note = W.Paragraph(parent, text, style);
            note.richText = false;
            return note;
        }

        public static void Fit(GameObject node, float width, float weight)
        {
            LayoutElement size = Widgets.Size(node, width, Sizes.Row);
            if (width > 0f) return;

            size.minWidth = 0f;
            size.preferredWidth = 0f;
            size.flexibleWidth = weight;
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
