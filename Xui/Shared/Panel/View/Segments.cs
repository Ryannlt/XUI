using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.View
{
    // Buttons joined edge to edge, rounded only on the outer ends, the one that is on underlined in Accent: the mockups' modes and toggles.
    public sealed class Segments
    {
        public const float Height = 34f;
        private const float Gap = 2f;
        // Both sides of a segment's label.
        private const float Padding = 24f;

        private readonly Widgets _w;

        public Segments(Widgets widgets)
        {
            _w = widgets;
        }

        // A spec's Primary marks the segment that is on.
        public GameObject Row(Transform parent, List<ButtonSpec> specs)
        {
            GameObject group = _w.Node("Segments", parent);
            _w.Row(group, Gap).childAlignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < specs.Count; i++) Segment(group.transform, specs[i], Ends(i, specs.Count));
            return group;
        }

        private static Corners Ends(int index, int count) =>
            (index == 0 ? Corners.TopLeft | Corners.BottomLeft : Corners.None) | (index == count - 1 ? Corners.TopRight | Corners.BottomRight : Corners.None);

        private void Segment(Transform group, ButtonSpec spec, Corners corners)
        {
            GameObject node = _w.Node("Segment", group);
            TextMeshProUGUI text = _w.Text(node.transform, spec.Label, (spec.Primary ? TextStyle.Small : TextStyle.SmallDim).Aligned(TextAlignmentOptions.Center));
            Widgets.Stretch(text.rectTransform, 0f);
            Widgets.Size(node, text.GetPreferredValues(spec.Label).x + Padding, Height);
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
    }
}
