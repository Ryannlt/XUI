using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.View;

namespace Xui.Shared.Panel.Pad
{
    // The wire strip's pad hints drawn as the pad's own buttons (Ryan, 2026-12-07): colored letters on an Xbox pad, the four shapes on a PlayStation one, keycaps for the rest.
    public sealed class PadHintBar
    {
        private const float Badge = 22f;
        private const float ShapeSize = 16f;
        private const float KeycapPad = 7f;
        private const float HintGap = 14f;
        private const float Half = 0.5f;
        private const string DPad = "D-pad";

        private static readonly Color KeycapFill = new(0.81f, 0.784f, 0.8f);
        private static readonly Color ShapeFill = new(0.914f, 0.89f, 0.902f);
        private static readonly Color[] LetterFills = { new(0.42f, 0.76f, 0.29f), new(0.88f, 0.27f, 0.23f), new(0.24f, 0.56f, 0.88f), new(0.91f, 0.76f, 0.18f) };
        private static readonly Color[] ShapeInks = { new(0.24f, 0.48f, 0.88f), new(0.88f, 0.27f, 0.23f), new(0.84f, 0.37f, 0.69f), new(0.18f, 0.71f, 0.6f) };

        private readonly Widgets _w;
        private readonly PadReader _pad;
        private readonly PadGlyphs _glyphs;

        public PadHintBar(Widgets widgets, PadReader pad, PadGlyphs glyphs)
        {
            _w = widgets;
            _pad = pad;
            _glyphs = glyphs;
        }

        public void Show(Transform bar, List<PadHint> hints)
        {
            if (bar == null) return;
            Widgets.Clear(bar);
            bool shapes = _pad.HasShapeButtons;
            for (int i = 0; i < hints.Count; i++)
            {
                if (i > 0) Widgets.Size(_w.Node("Gap", bar), HintGap, Badge);
                Hint(bar, hints[i], shapes);
            }
        }

        private void Hint(Transform bar, PadHint hint, bool shapes)
        {
            bool drewPad = false;
            foreach (PadButton button in hint.Buttons)
            {
                bool direction = button <= PadButton.Right;
                if (direction && drewPad) continue;
                drewPad |= direction;
                if (FaceOf(button, out FaceShape face)) Face(bar, face, shapes);
                else Keycap(bar, direction ? DPad : _pad.Label(button));
            }
            _w.Text(bar, hint.Word, TextStyle.SmallDim);
        }

        private static bool FaceOf(PadButton button, out FaceShape face)
        {
            face = button == PadButton.Press ? FaceShape.Cross : button == PadButton.Back ? FaceShape.Circle : button == PadButton.Delete ? FaceShape.Square : FaceShape.Triangle;
            return button == PadButton.Press || button == PadButton.Back || button == PadButton.Delete || button == PadButton.Find || button == PadButton.Space;
        }

        private void Face(Transform bar, FaceShape face, bool shapes)
        {
            GameObject badge = _w.Node("Face", bar);
            Widgets.Size(badge, Badge, Badge);
            Image fill = badge.AddComponent<Image>();
            fill.sprite = _w.Shapes.Pill;
            fill.type = Image.Type.Sliced;
            fill.color = shapes ? ShapeFill : LetterFills[(int)face];
            if (shapes) Shape(badge.transform, face);
            else Widgets.Stretch(_w.Text(badge.transform, Letter(face), new TextStyle(Sizes.Tiny, Palette.OnAccent, TextAlignmentOptions.Center, true)).rectTransform, 0f);
        }

        private void Shape(Transform badge, FaceShape face)
        {
            GameObject node = _w.Node("Shape", badge);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(Half, Half);
            rect.sizeDelta = new Vector2(ShapeSize, ShapeSize);
            Image image = node.AddComponent<Image>();
            image.sprite = _glyphs.Of(face);
            image.color = ShapeInks[(int)face];
            image.raycastTarget = false;
        }

        // The letter the Xbox pad prints on that button: the game gives the same word for it.
        private string Letter(FaceShape face)
        {
            PadButton button = face == FaceShape.Cross ? PadButton.Press : face == FaceShape.Circle ? PadButton.Back : face == FaceShape.Square ? PadButton.Delete : PadButton.Find;
            return _pad.Label(button);
        }

        private void Keycap(Transform bar, string label)
        {
            GameObject cap = _w.Node("Keycap", bar);
            Image fill = _w.Box(cap, KeycapFill, Color.clear);
            fill.raycastTarget = false;
            TextMeshProUGUI text = _w.Text(cap.transform, label, new TextStyle(Sizes.Tiny, Palette.OnAccent, TextAlignmentOptions.Center, true));
            Widgets.Stretch(text.rectTransform, 0f);
            Widgets.Size(cap, text.GetPreferredValues(label).x + KeycapPad + KeycapPad, Badge);
        }
    }
}
