using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.View;

namespace Xui.Shared.Panel.Kit
{
    // What the pad's d-pad does to a control that takes both directions once grabbed: the color square and the spot grid.
    // Stepped, when set, also takes left and right before the control is grabbed; Released runs when the pad lets go.
    public sealed class PlaneSpec
    {
        public Action<int, int> Moved { get; set; }
        public Action<int> Stepped { get; set; }
        public Action Released { get; set; }
    }

    // The color being edited, the one it started from, and what each change does; changes arrive while dragging, so the owner decides when to redraw.
    // Allows, when set, fences the picker: hatched where it says no, and every pick moved to the nearest color it allows.
    public readonly struct ColorSpec
    {
        public ColorSpec(Hsv now, Color was, (Action<Hsv> Changed, Func<Hsv, bool> Allows) handlers)
        {
            Now = now;
            Was = was;
            Changed = handlers.Changed;
            Allows = handlers.Allows;
        }

        public Hsv Now { get; }
        public Color Was { get; }
        public Action<Hsv> Changed { get; }
        public Func<Hsv, bool> Allows { get; }
    }

    // The two-way pickers: a color square with a hue strip (Ryan, 2026-12-10, mockup appearance.html) and the screen as nine spots.
    public sealed class Pickers : IDisposable
    {
        public const int SpotColumns = 3;
        public const int SpotCount = SpotColumns * SpotColumns;
        private const float SquareWidth = 240f;
        private const float SquareHeight = 170f;
        private const float DotOuter = 16f;
        private const float DotInner = 10f;
        private const float ValuesWidth = 140f;
        private const float BigSwatch = 40f;
        private const float SpotCellWidth = 52f;
        private const float SpotCellHeight = 32f;
        private const float SpotGap = 3f;
        private const float SpotInset = 4f;
        private const float HueTop = 359f;
        private const float SquareStep = 0.02f;
        private const float MarkShare = 0.5f;
        private const int ChoicesPerLine = 3;
        private const float Half = 0.5f;
        private const float FullTurn = 360f;

        private static readonly string[] SpotNames = { "Top left", "Top", "Top right", "Left", "Center", "Right", "Bottom left", "Bottom", "Bottom right" };

        private readonly KitParts _p;
        private readonly Fields _fields;
        private readonly Buttons _buttons;
        private readonly FenceMarks _marks = new();

        public Pickers(KitParts parts, Fields fields, Buttons buttons)
        {
            _p = parts;
            _fields = fields;
            _buttons = buttons;
        }

        public void Dispose() => _marks.Dispose();

        // The square, the hue strip under it and the gap between, for a row that must hold the whole picker.
        public static float ColorHeight => SquareHeight + Sizes.Group + Sizes.Thumb;

        public void Color(Transform parent, ColorSpec spec)
        {
            GameObject picker = _p.Node("ColorPicker", parent);
            _p.Row(picker, Sizes.Group).childAlignment = TextAnchor.UpperLeft;
            GameObject left = _p.Node("Pick", picker.transform);
            _p.Column(left, Sizes.Group);
            var state = new PickerState(spec) { Marks = _marks };
            Square(left.transform, state);
            state.Strip = HueStrip(left.transform, state);
            Values(picker.transform, state);
            state.Show();
        }

        // Named colors three to a line, each a swatch and its name, the picked one Accent-filled and underlined like a segment: which color the picker edits.
        public void ColorChoices(Transform parent, IReadOnlyList<(string Name, Color Color)> colors, (int Picked, Action<int> Pick) pick)
        {
            GameObject grid = _p.Node("ColorChoices", parent);
            _p.Column(grid, Sizes.Gap);
            Transform line = null;
            for (int i = 0; i < colors.Count; i++)
            {
                if (i % ChoicesPerLine == 0) line = Line(grid.transform);
                int index = i;
                ColorChoice(line, colors[i], (index == pick.Picked, () => pick.Pick(index)));
            }
        }

        private Transform Line(Transform grid)
        {
            GameObject line = _p.Node("Line", grid);
            KitParts.Size(line, 0f, Sizes.Segment);
            _p.Row(line, Sizes.Gap).childForceExpandHeight = true;
            return line.transform;
        }

        private void ColorChoice(Transform line, (string Name, Color Color) color, (bool Picked, Action Clicked) choice)
        {
            GameObject node = _p.Node("ColorChoice", line);
            KitParts.Share(node, 1f, Sizes.Segment);
            _p.Clickable(node, choice.Picked ? Palette.AccentFill : Palette.Raised, choice.Clicked);
            _p.Row(node, Sizes.SwatchGap, KitParts.Sides(Sizes.FaceInset, 0f)).childAlignment = TextAnchor.MiddleLeft;
            GameObject swatch = _p.Swatch(node.transform, color.Color);
            _p.Border(swatch.transform, Palette.Dim).pixelsPerUnitMultiplier = Sizes.SwatchCornerScale;
            KitParts.Grow(_p.Text(node.transform, color.Name, choice.Picked ? TextStyle.Small : TextStyle.SmallDim).gameObject, Sizes.Segment);
            if (choice.Picked) _p.Strip(node.transform, Palette.Accent, (Side.Bottom, Sizes.Underline));
        }

        // The screen as three by three cells, each its own button as ULX's position grid is, the panel drawn in the picked one (Ryan, 2026-12-10).
        // The pad walks the cells like any controls and presses one with A.
        public void Spots(Transform parent, int spot, Action<int> picked)
        {
            GameObject grid = _p.Node("Spots", parent);
            KitParts.Size(grid, SpotSpan(SpotCellWidth), SpotSpan(SpotCellHeight));
            _p.Box(grid, Palette.Rail, Palette.Line).raycastTarget = false;
            for (int i = 0; i < SpotCount; i++)
            {
                int index = i;
                SpotCell(grid.transform, index, (index == spot, () => picked(index)));
            }
        }

        public static string SpotName(int spot) => spot >= 0 && spot < SpotCount ? SpotNames[spot] : string.Empty;

        private static float SpotSpan(float cell) => cell * SpotColumns + SpotGap * (SpotColumns - 1) + SpotInset + SpotInset;

        private void SpotCell(Transform grid, int index, (bool Picked, Action Clicked) cell)
        {
            GameObject node = _p.Node("Spot", grid);
            var rect = (RectTransform)node.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(SpotCellWidth, SpotCellHeight);
            rect.anchoredPosition = new Vector2(SpotInset + index % SpotColumns * (SpotCellWidth + SpotGap), -(SpotInset + index / SpotColumns * (SpotCellHeight + SpotGap)));
            node.AddComponent<LayoutElement>().ignoreLayout = true;
            _p.Clickable(node, cell.Picked ? Palette.AccentFill : Palette.Raised, cell.Clicked);
            if (!cell.Picked) return;

            _p.Border(node.transform, Palette.Accent);
            GameObject mark = _p.Node("Window", node.transform);
            KitParts.Centered((RectTransform)mark.transform, new Vector2(SpotCellWidth * MarkShare, SpotCellHeight * MarkShare));
            _p.Box(mark, Palette.Accent, UnityEngine.Color.clear).raycastTarget = false;
        }

        // The pointer inside a rect, from 0 at its bottom left to 1 at its top right, clamped to it.
        private static Vector2 PointerAt(RectTransform rect)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, Input.mousePosition, null, out Vector2 local);
            Rect box = rect.rect;
            return new Vector2(Mathf.Clamp01((local.x - box.xMin) / box.width), Mathf.Clamp01((local.y - box.yMin) / box.height));
        }

        // Saturation runs left to right and brightness bottom to top over the hue: two ramps laid over one colored fill, so nothing is redrawn per hue.
        private void Square(Transform parent, PickerState state)
        {
            GameObject square = _p.Node("Square", parent);
            KitParts.Size(square, SquareWidth, SquareHeight);
            state.Hue = square.AddComponent<Image>();
            Ramp(square.transform, _p.Shapes.WhiteAcross);
            Ramp(square.transform, _p.Shapes.BlackUp);
            if (state.Spec.Allows != null) state.SquareMask = Mask(square.transform);
            state.Dot = Dot(square.transform, state);
            var button = square.AddComponent<Button>();
            button.targetGraphic = state.Hue;
            button.transition = Selectable.Transition.None;
            void Follow() => state.Change(PickAt((RectTransform)square.transform, state.Now.Hue));
            _p.Listen(button.onClick, Follow);
            square.AddComponent<DragHandle>().Dragged = _ => Follow();
            _p.Plane(square, new PlaneSpec { Moved = (dx, dy) => state.Change(Nudged(state.Now, dx, dy)) });
        }

        private static Hsv PickAt(RectTransform square, float hue)
        {
            Vector2 at = PointerAt(square);
            return new Hsv(hue, at.x, at.y);
        }

        private static Hsv Nudged(Hsv now, int dx, int dy) =>
            new(now.Hue, Mathf.Clamp01(now.Saturation + dx * SquareStep), Mathf.Clamp01(now.Value + dy * SquareStep));

        private Image Mask(Transform over)
        {
            Image mask = _p.Overlay("Fence", over).AddComponent<Image>();
            mask.raycastTarget = false;
            return mask;
        }

        private void Ramp(Transform square, Sprite sprite)
        {
            GameObject node = _p.Overlay("Ramp", square);
            Image image = node.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
        }

        private RectTransform Dot(Transform square, PickerState state)
        {
            GameObject outer = _p.Node("Dot", square);
            outer.AddComponent<LayoutElement>().ignoreLayout = true;
            ((RectTransform)outer.transform).sizeDelta = new Vector2(DotOuter, DotOuter);
            _p.Fill(outer, _p.Shapes.Pill, UnityEngine.Color.white).raycastTarget = false;
            GameObject inner = _p.Node("Inside", outer.transform);
            KitParts.Centered((RectTransform)inner.transform, new Vector2(DotInner, DotInner));
            state.DotFill = _p.Fill(inner, _p.Shapes.Pill, UnityEngine.Color.black);
            state.DotFill.raycastTarget = false;
            return (RectTransform)outer.transform;
        }

        // The hue strip is a slider over a rainbow track, so the pad's left and right change it as they change any slider.
        private Slider HueStrip(Transform parent, PickerState state)
        {
            GameObject node = _p.Node("HueStrip", parent);
            KitParts.Size(node, SquareWidth, Sizes.Thumb);
            var slider = node.AddComponent<Slider>();
            GameObject track = _p.Overlay("Track", node.transform);
            Image rainbow = track.AddComponent<Image>();
            rainbow.sprite = _p.Shapes.Hues;
            if (state.Spec.Allows != null) Mask(node.transform).sprite = _marks.Hues(ColorFence.Hues(state.Spec.Allows));
            GameObject area = _p.Node("Thumbs", node.transform);
            KitParts.Inset((RectTransform)area.transform, Sizes.Thumb * Half);
            GameObject thumb = _p.Node("Thumb", area.transform);
            slider.targetGraphic = _p.Fill(thumb, _p.Shapes.Pill, UnityEngine.Color.white);
            slider.handleRect = (RectTransform)thumb.transform;
            slider.handleRect.sizeDelta = new Vector2(Sizes.Track, 0f);
            HueRange(slider);
            _p.Listen(slider.onValueChanged, hue => state.Change(new Hsv(hue, state.Now.Saturation, state.Now.Value)));
            return slider;
        }

        private static void HueRange(Slider slider)
        {
            slider.minValue = 0f;
            slider.maxValue = HueTop;
            slider.wholeNumbers = true;
        }

        private void Values(Transform picker, PickerState state)
        {
            GameObject side = _p.Node("Values", picker.transform);
            KitParts.Size(side, ValuesWidth, 0f);
            _p.Column(side, Sizes.Gap);
            _p.Text(side.transform, "Hex", TextStyle.SmallDim);
            state.HexField = _fields.Text(side.transform, new FieldSpec(string.Empty, "#RRGGBB", ValuesWidth), typed => Typed(state, typed));
            GameObject pair = _p.Node("WasNow", side.transform);
            _p.Row(pair, Sizes.Group).childForceExpandWidth = false;
            Labeled(pair.transform, "Was", state.Spec.Was);
            state.NowSwatch = Labeled(pair.transform, "Now", state.Spec.Was);
            _buttons.Press(side.transform, new ButtonSpec("Back to was", () => state.Change(ColorMath.ToHsv(state.Spec.Was))));
        }

        private static void Typed(PickerState state, string typed)
        {
            if (RichName.TryParseHex((typed ?? string.Empty).Trim(), out Color color)) state.Change(ColorMath.ToHsv(color));
            else state.Show();
        }

        private Image Labeled(Transform pair, string word, Color color)
        {
            GameObject column = _p.Node(word, pair);
            KitParts.Size(column, BigSwatch, 0f);
            VerticalLayoutGroup stack = _p.Column(column, Sizes.Border + Sizes.Border);
            stack.childAlignment = TextAnchor.UpperCenter;
            stack.childForceExpandWidth = false;
            GameObject swatch = _p.Node("Swatch", column.transform);
            KitParts.Size(swatch, BigSwatch, BigSwatch);
            Image fill = _p.Box(swatch, color, Palette.Line);
            _p.Text(column.transform, word, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Center));
            return fill;
        }

        // The picker's own parts, repainted in place on every change so a drag is never rebuilt under the pointer.
        private sealed class PickerState
        {
            public PickerState(ColorSpec spec)
            {
                Spec = spec;
                Now = spec.Now;
            }

            public ColorSpec Spec { get; }
            public Hsv Now { get; private set; }
            public Image Hue { get; set; }
            public RectTransform Dot { get; set; }
            public Image DotFill { get; set; }
            public Slider Strip { get; set; }
            public TMP_InputField HexField { get; set; }
            public Image NowSwatch { get; set; }
            public Image SquareMask { get; set; }
            public FenceMarks Marks { get; set; }
            private float _maskHue = -1f;

            public void Change(Hsv next)
            {
                Now = ColorFence.Nearest(new Hsv((next.Hue % FullTurn + FullTurn) % FullTurn, next.Saturation, next.Value), Spec.Allows);
                Show();
                Spec.Changed?.Invoke(Now);
            }

            public void Show()
            {
                Color color = ColorMath.FromHsv(Now);
                Hue.color = ColorMath.FromHsv(new Hsv(Now.Hue, 1f, 1f));
                Dot.anchorMin = Dot.anchorMax = new Vector2(Now.Saturation, Now.Value);
                Dot.anchoredPosition = Vector2.zero;
                DotFill.color = color;
                Strip.SetValueWithoutNotify(Now.Hue);
                HexField.SetTextWithoutNotify(RichName.Hex(color));
                NowSwatch.color = color;
                ShowFence();
            }

            // The square's open part depends on the hue, so it is hatched again only when the hue moves.
            private void ShowFence()
            {
                if (SquareMask == null || Mathf.Approximately(_maskHue, Now.Hue)) return;
                _maskHue = Now.Hue;
                SquareMask.sprite = Marks.Square(ColorFence.Square(Now.Hue, Spec.Allows));
            }
        }
    }
}
