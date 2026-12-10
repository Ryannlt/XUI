using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.View;

namespace Xui.Shared.Panel.Kit
{
    // Every button: the slanted one of option columns and bars, and the compact one of table rows, as a word or the game's icon.
    // A spec with a confirm key asks twice, and an armed button is drawn inverted, an Accent ring and label on the dark (Ryan, 2026-12-09).
    public sealed class Buttons
    {
        // The mockup's button padding: a label longer than the minimum width widens its button instead of being cut.
        private const float ButtonPad = 18f;
        private const float CompactPad = 10f;
        private const float IconSize = 16f;
        private const float Half = 0.5f;
        private const string ConfirmLabel = "Confirm";

        private readonly KitParts _p;
        private readonly ConfirmButtons _confirms;

        public Buttons(KitParts parts, ConfirmButtons confirms)
        {
            _p = parts;
            _confirms = confirms;
        }

        // Raised with a Dim label, or solid Accent with a dark bold label when primary.
        public Button Press(Transform parent, ButtonSpec spec)
        {
            GameObject node = _p.Node("Button", parent);
            // In the Unity preview a SlantedGraphic came without the CanvasRenderer its base class requires (2026-11-18), so it is added first.
            node.AddComponent<CanvasRenderer>();
            var shape = node.AddComponent<SlantedGraphic>();
            shape.Lean = Sizes.Slant;
            shape.Radius = Sizes.Corner;
            var button = node.AddComponent<Button>();
            button.targetGraphic = shape;
            TextMeshProUGUI label = _p.Text(node.transform, spec.Label, new TextStyle(Sizes.Small, Palette.Dim, TextAlignmentOptions.Center));
            KitParts.Inset(label.rectTransform, Sizes.Slant);
            float width = Mathf.Max(Sizes.ButtonMin, Widest(label, spec, spec.Primary) + ButtonPad + ButtonPad);
            KitParts.Size(node, width, Sizes.Control);
            Wire(button, spec, armed => PaintSlanted(shape, label, (spec, armed)));
            return button;
        }

        // A table row's button: a word on Window, smaller than a slanted one so a row of them fits beside the cells.
        public GameObject Row(Transform parent, ButtonSpec spec, float height = Sizes.CompactButton)
        {
            GameObject node = _p.Node("Button", parent);
            TextMeshProUGUI text = _p.Text(node.transform, spec.Label, TextStyle.Small.Aligned(TextAlignmentOptions.Center));
            KitParts.Stretch(text.rectTransform, 0f);
            KitParts.Size(node, Widest(text, spec, false) + CompactPad + CompactPad, height);
            Button button = _p.Clickable(node, Palette.Window, null);
            Image fill = node.GetComponent<Image>();
            Image ring = spec.Confirms ? _p.Border(node.transform, Palette.Accent) : null;
            Wire(button, spec, armed => PaintCompact((fill, ring, text), (spec, armed)));
            return node;
        }

        // A table row's button as the game's icon, or its word when the game has none or it asks twice, so an armed one can say Confirm.
        public GameObject Icon(Transform parent, ButtonSpec spec, Sprite sprite)
        {
            if (sprite == null || spec.Confirms) return Row(parent, spec);

            GameObject node = _p.Node("Icon", parent);
            KitParts.Size(node, Sizes.IconButton, Sizes.CompactButton);
            Button button = _p.Clickable(node, Palette.Window, null);
            GameObject glyph = _p.Node("Glyph", node.transform);
            KitParts.Stretch((RectTransform)glyph.transform, (Sizes.CompactButton - IconSize) * Half);
            Image image = glyph.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = Palette.Ink;
            image.raycastTarget = false;
            if (spec.Clicked != null) _p.Listen(button.onClick, () => spec.Clicked());
            return node;
        }

        // A button that asks twice is as wide as its longer word, so arming it never changes the row's layout.
        // Each word is measured in the weight it is drawn in: the label bold when idleBold (a primary slanted button), Confirm always bold.
        // Measured plain, "Restart round" lost its end (Ryan's preview, 2026-12-10).
        private static float Widest(TextMeshProUGUI label, ButtonSpec spec, bool idleBold)
        {
            FontStyles drawn = label.fontStyle;
            label.fontStyle = idleBold ? FontStyles.Bold : FontStyles.Normal;
            float widest = KitParts.WidthOf(label, spec.Label);
            label.fontStyle = FontStyles.Bold;
            if (spec.Confirms) widest = Mathf.Max(widest, KitParts.WidthOf(label, ConfirmLabel));
            label.fontStyle = drawn;
            return widest;
        }

        private void Wire(Button button, ButtonSpec spec, Action<bool> paint)
        {
            Action clicked = spec.Confirms ? _confirms.Attach(button, spec, paint) : spec.Clicked;
            if (!spec.Confirms) paint(false);
            if (clicked != null) _p.Listen(button.onClick, () => clicked());
        }

        private static void PaintSlanted(SlantedGraphic shape, TextMeshProUGUI label, (ButtonSpec Spec, bool Armed) state)
        {
            label.text = state.Armed ? ConfirmLabel : state.Spec.Label;
            shape.SetRing(state.Armed ? Sizes.Ring : 0f);
            shape.color = state.Armed || state.Spec.Primary ? Palette.Accent : Palette.Raised;
            label.color = state.Armed ? Palette.Accent : state.Spec.Primary ? Palette.OnAccent : Palette.Dim;
            label.fontStyle = state.Armed || state.Spec.Primary ? FontStyles.Bold : FontStyles.Normal;
        }

        private static void PaintCompact((Image Fill, Image Ring, TextMeshProUGUI Label) parts, (ButtonSpec Spec, bool Armed) state)
        {
            parts.Label.text = state.Armed ? ConfirmLabel : state.Spec.Label;
            parts.Fill.color = state.Armed ? Color.clear : Palette.Window;
            if (parts.Ring != null) parts.Ring.enabled = state.Armed;
            parts.Label.color = state.Armed ? Palette.Accent : Palette.Ink;
            parts.Label.fontStyle = state.Armed ? FontStyles.Bold : FontStyles.Normal;
        }
    }
}
