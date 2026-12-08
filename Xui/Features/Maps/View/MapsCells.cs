using System;
using Holdfast.Modding;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Players.View;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Panel.View;

namespace Xui.Features.Maps.View
{
    public sealed class MapsCells
    {
        public const float Spacing = 10f;
        public const int Inset = 16;
        private const float MarkPad = 14f;
        private const string Versus = "vs";

        public MapsCells(Widgets widgets, Popup popup, MapPictures pictures)
        {
            W = widgets;
            Popup = popup;
            Pictures = pictures;
            Segments = new Segments(widgets);
        }

        public Widgets W { get; }

        public Popup Popup { get; }

        public Segments Segments { get; }

        public MapPictures Pictures { get; }

        public GameObject Line(Transform parent, string name, float height)
        {
            GameObject row = W.Node(name, parent);
            Widgets.Size(row, 0f, height);
            W.Row(row, Spacing, new RectOffset(Inset, Inset, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            return row;
        }

        // width 0 grows to fill what the row has left.
        public TextMeshProUGUI Cell(Transform row, (string Text, float Width) cell, TextStyle style)
        {
            TextMeshProUGUI text = W.Text(row, cell.Text, style);
            LayoutElement size = Widgets.Size(text.gameObject, cell.Width, Sizes.Row);
            if (cell.Width <= 0f) size.flexibleWidth = 1f;
            return text;
        }

        public TextMeshProUGUI Note(Transform parent, string text, TextStyle style) => W.Paragraph(parent, text, style);

        public void Mark(Transform row, string word, Color color)
        {
            TextMeshProUGUI text = W.Text(row, word, TextStyle.Small.Colored(color).Strong());
            Widgets.Size(text.gameObject, text.GetPreferredValues(word).x + MarkPad, Sizes.Row);
        }

        public void Sides(Transform row, (string Attacking, string Defending) sides, float width)
        {
            GameObject cell = W.Node("Sides", row);
            Widgets.Size(cell, width, Sizes.Row);
            W.Row(cell, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            Side(cell.transform, sides.Attacking);
            Sized(cell.transform, Versus, TextStyle.SmallDim);
            Side(cell.transform, sides.Defending);
        }

        public Transform Labeled(Transform column, string label, bool changed)
        {
            GameObject row = W.Node(label, column);
            Widgets.Size(row, 0f, Sizes.Control);
            W.Row(row, Spacing).childAlignment = TextAnchor.MiddleLeft;
            Cell(row.transform, (label, Sizes.Label), changed ? TextStyle.Small.Colored(Palette.Gold) : TextStyle.SmallDim);
            GameObject control = W.Node("Control", row.transform);
            Widgets.Size(control, 0f, Sizes.Control).flexibleWidth = 1f;
            W.Row(control, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            return control.transform;
        }

        // The face takes the height of the row it sits in, so a dropdown among the chips stays chip height (Ryan, 2026-12-07).
        public void Dropdown(Transform control, PopupRequest request, float height = Sizes.Control)
        {
            GameObject face = W.Node("Dropdown", control);
            Widgets.Size(face, 0f, height).flexibleWidth = 1f;
            PanelChoice shown = request.Choices.Find(c => c.Value == request.Current) ?? request.Choices.Find(c => c.Value.Length == 0);
            Color? swatch = request.Colors.TryGetValue(request.Current, out Color color) ? color : null;
            W.DropdownFace(face, () => Popup.Open((RectTransform)face.transform, request)).Show(shown?.Label ?? string.Empty, request.Current.Length == 0, swatch);
        }

        public static Color FactionColor(string faction) => Enum.TryParse(faction, true, out FactionCountry country) ? FactionColors.Of(country) : Palette.Faint;

        private void Side(Transform cell, string faction)
        {
            if (faction.Length > 0) W.Swatch(cell, FactionColor(faction));
            Sized(cell, faction.Length > 0 ? faction : "-", TextStyle.Small);
        }

        private void Sized(Transform cell, string word, TextStyle style)
        {
            TextMeshProUGUI text = W.Text(cell, word, style);
            Widgets.Size(text.gameObject, text.GetPreferredValues(word).x, Sizes.Row);
        }
    }
}
