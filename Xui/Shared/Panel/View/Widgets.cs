using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Xui.Shared.Panel.View
{
    public enum Side
    {
        Top,
        Bottom,
        Left,
    }

    // The panel's building blocks, drawn to the agreed mockup's CSS (D:\Holdfast\Mockups\XUI\panel.html), so the columns read as what they contain.
    // Layout groups size rows to their content; nothing is measured by hand.
    // A label is only ever inset sideways: TMP hides a whole line whose box is shorter than the line, which once blanked every button and number box.
    public sealed class Widgets
    {
        // Both sides of a chip's label.
        private const float ChipPadding = 24f;
        private const int CaretWidth = 2;
        private const float SwitchWidth = 56f;
        private const float SwitchHeight = 28f;
        private const float KnobSize = 22f;
        private const float KnobInset = 3f;
        private const float TextInset = 10f;
        private const float CaretSize = 9f;
        private const float CaretStroke = 2f;
        private const float CaretRight = 14f;
        private const float CaretTurn = 45f;
        private const float Half = 0.5f;
        private const float ScrollStep = 40f;
        private const float PinSlot = 24f;
        private const float PinStar = 18f;
        private const int PillArrowInset = 12;
        private const float FoldSlot = 16f;
        private const float PlainSliderMin = 160f;

        // The mockup's button padding: a label longer than the minimum width widens its button instead of being cut.
        private const float ButtonPad = 18f;
        private const string ConfirmLabel = "Confirm";

        // The mockup's hover is white at 6% over the row, and a press a little more.
        private static readonly Color Pressed = new(1f, 1f, 1f, 0.1f);

        private readonly Shapes _shapes;
        private readonly PanelFont _font;
        private readonly List<UnityEventBase> _listened = new();
        private readonly List<UnityEventBase> _frameListened = new();

        public Widgets(Shapes shapes, PanelFont font, string prefix)
        {
            _shapes = shapes;
            _font = font;
            Prefix = prefix;
        }

        public string Prefix { get; }

        public Shapes Shapes => _shapes;

        // While true, new listeners belong to the window's frame, which lives until the panel is disposed, not to content rebuilt on every change.
        public bool BuildingFrame { get; set; }

        // Every uGUI listener the kit adds is remembered and removed before its control is destroyed (HF0010).
        public void ReleaseContentListeners() => Release(_listened);

        public void ReleaseAllListeners()
        {
            Release(_listened);
            Release(_frameListened);
        }

        public GameObject Node(string name, Transform parent)
        {
            var node = new GameObject(Prefix + name);
            node.AddComponent<RectTransform>();
            node.transform.SetParent(parent, false);
            return node;
        }

        // A rounded fill, with a 1 px border over it when border has any alpha.
        public Image Box(GameObject node, Color fill, Color border)
        {
            Image image = Sliced(node, _shapes.Rounded, fill);
            if (border.a > 0f) Border(node.transform, border);
            return image;
        }

        // Rounds only the given corners of a node's box, as joined segments need.
        public void Round(GameObject node, Corners corners) => node.GetComponent<Image>().sprite = _shapes.Fill(corners);

        // A part of the window's frame: Window fill and a Dim border, rounded only at the corners asked for.
        public void Frame(GameObject node, Corners corners)
        {
            Sliced(node, _shapes.Fill(corners), Palette.Window);
            Border(node.transform, Palette.Dim, corners);
        }

        public Image Border(Transform parent, Color color, Corners corners = Corners.All)
        {
            GameObject edge = Node("Border", parent);
            Stretch((RectTransform)edge.transform, 0f);
            edge.AddComponent<LayoutElement>().ignoreLayout = true;
            Image image = Sliced(edge, _shapes.Border(corners), color);
            image.raycastTarget = false;
            return image;
        }

        // A straight 1 px line along one side of its parent, as the mockup's single-side borders.
        public void Edge(Transform parent, Color color, Side side)
        {
            bool vertical = side == Side.Left;
            float at = side == Side.Top ? 1f : 0f;
            GameObject line = Node("Edge", parent);
            var rect = (RectTransform)line.transform;
            rect.anchorMin = vertical ? new Vector2(at, 0f) : new Vector2(0f, at);
            rect.anchorMax = vertical ? new Vector2(at, 1f) : new Vector2(1f, at);
            rect.pivot = new Vector2(vertical ? at : Half, vertical ? Half : at);
            rect.sizeDelta = vertical ? new Vector2(Sizes.Border, 0f) : new Vector2(0f, Sizes.Border);
            Image image = line.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            line.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        public TextMeshProUGUI Text(Transform parent, string text, TextStyle style)
        {
            var label = Node("Text", parent).AddComponent<TextMeshProUGUI>();
            label.text = text ?? string.Empty;
            label.fontSize = style.Size;
            label.color = style.Color;
            label.alignment = style.Align;
            label.fontStyle = style.Bold ? FontStyles.Bold : FontStyles.Normal;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.richText = false;
            label.raycastTarget = false;
            _font.Apply(label);
            return label;
        }

        // Help, descriptions and labels that may run long wrap instead of being cut.
        public TextMeshProUGUI Paragraph(Transform parent, string text, TextStyle style)
        {
            TextMeshProUGUI label = Text(parent, text, style.Aligned(TextAlignmentOptions.TopLeft));
            label.enableWordWrapping = true;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        // The slanted action button: Raised with a Dim label, or solid Accent with a dark bold label when primary.
        public Button Press(Transform parent, ButtonSpec spec)
        {
            GameObject node = Node("Button", parent);
            // In the Unity preview a SlantedGraphic came without the CanvasRenderer its base class requires (2026-11-18), so it is added first.
            node.AddComponent<CanvasRenderer>();
            var shape = node.AddComponent<SlantedGraphic>();
            shape.Lean = Sizes.Slant;
            shape.Radius = Sizes.Corner;
            var button = node.AddComponent<Button>();
            button.targetGraphic = shape;
            TextMeshProUGUI label = Text(node.transform, spec.Label, new TextStyle(Sizes.Small, Palette.Dim, TextAlignmentOptions.Center));
            Paint(shape, label, spec.Primary);
            Inset(label.rectTransform, Sizes.Slant);
            Size(node, Mathf.Max(Sizes.ButtonMin, label.GetPreferredValues(spec.Label).x + ButtonPad + ButtonPad), Sizes.Control);
            if (spec.Clicked != null) Listen(button.onClick, () => spec.Clicked());
            return button;
        }

        // "Confirm" is the one label short enough for any button, so an armed button shows it instead of its own.
        public static void Arm(Button button, ButtonSpec spec, bool armed)
        {
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.text = armed ? ConfirmLabel : spec.Label;
            Paint(button.targetGraphic, label, armed || spec.Primary);
        }

        private static void Paint(Graphic shape, TextMeshProUGUI label, bool solid)
        {
            shape.color = solid ? Palette.Accent : Palette.Raised;
            label.color = solid ? Palette.OnAccent : Palette.Dim;
            label.fontStyle = solid ? FontStyles.Bold : FontStyles.Normal;
        }

        // A small rounded chip of an arena's color.
        public GameObject Swatch(Transform parent, Color color)
        {
            GameObject swatch = Node("Swatch", parent);
            Size(swatch, Sizes.Swatch, Sizes.Swatch);
            Image chip = Box(swatch, color, Color.clear);
            chip.raycastTarget = false;
            chip.pixelsPerUnitMultiplier = Sizes.SwatchCornerScale;
            return swatch;
        }

        // A list group's header (xui-pill-groups): a pill with its name on the left and the fold chevron on the right, AccentFill while open.
        // The spec's Primary marks it open; label is the name's color, Gold where something under it is staged.
        public void GroupPill(Transform list, ButtonSpec spec, Color label)
        {
            GameObject slot = Node("Group", list);
            Size(slot, 0f, Sizes.PillRow + Sizes.PillGap);
            Row(slot, 0f, new RectOffset((int)Sizes.PillInset, (int)Sizes.PillInset, 0, (int)Sizes.PillGap));
            GameObject pill = Node("Pill", slot.transform);
            Size(pill, 0f, Sizes.PillRow).flexibleWidth = 1f;
            Pill(pill, spec.Primary ? Palette.AccentFill : Palette.Raised, spec.Clicked);
            Row(pill, Sizes.Gap, new RectOffset((int)Sizes.Pad, PillArrowInset, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            Size(Text(pill.transform, spec.Label, TextStyle.Body.Strong().Colored(label)).gameObject, 0f, Sizes.PillRow).flexibleWidth = 1f;
            FoldMark(pill.transform, FoldSlot, spec.Primary);
        }

        // A favorite's mark: a Dim star outline while off, a filled Gold star while on, in a square that takes the click. The game's font has no star glyph.
        public void Pin(Transform parent, bool on, Action clicked)
        {
            GameObject slot = Node("Pin", parent);
            Size(slot, PinSlot, PinSlot);
            Clickable(slot, Color.clear, clicked);
            GameObject star = Node("Star", slot.transform);
            var rect = (RectTransform)star.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(Half, Half);
            rect.sizeDelta = new Vector2(PinStar, PinStar);
            Image image = star.AddComponent<Image>();
            image.sprite = _shapes.Star(on);
            image.color = on ? Palette.Gold : Palette.Dim;
            image.raycastTarget = false;
        }

        // A parent row's fold mark: the dropdown's chevron, pointing right while folded and down while open.
        public void FoldMark(Transform row, float width, bool open)
        {
            GameObject slot = Node("Fold", row);
            Size(slot, width, Sizes.Row);
            RectTransform rect = Chevron(slot.transform, open ? -CaretTurn : CaretTurn);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(Half, Half);
        }

        // A masked viewport inset from the node's edges, over content that grows downward with its children; the caller lays the content out.
        public ScrollRect Scroll(GameObject node, float inset)
        {
            RectTransform viewRect = Viewport(node.transform, inset);
            GameObject content = Node("Content", viewRect);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(Half, 1f);
            contentRect.sizeDelta = Vector2.zero;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = node.AddComponent<ScrollRect>();
            scroll.viewport = viewRect;
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = ScrollStep;
            return scroll;
        }

        // Clear, so the wheel scrolls over the column's empty space too.
        private RectTransform Viewport(Transform node, float inset)
        {
            GameObject viewport = Node("Viewport", node);
            viewport.AddComponent<RectMask2D>();
            viewport.AddComponent<Image>().color = Color.clear;
            return Stretch((RectTransform)viewport.transform, inset);
        }

        // Destroy is deferred to the end of the frame, so the old children are hidden at once or the new ones lay out beside them.
        // Borders and edges stand outside the layout and stay.
        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (child.GetComponent<LayoutElement>() is { ignoreLayout: true }) continue;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        // A square bordered box button, as the stepper's minus and plus are.
        public Button Step(Transform parent, string label, Action clicked)
        {
            GameObject node = Node("Step", parent);
            Size(node, Sizes.Control, Sizes.Control);
            Box(node, Palette.Raised, Palette.Line);
            Button button = Hoverable(node, clicked);
            Stretch(Text(node.transform, label, TextStyle.Heading.Aligned(TextAlignmentOptions.Center)).rectTransform, 0f);
            return button;
        }

        // A row, tab or face that takes clicks: its own fill stays as given, and a white overlay shows hover and press, so nothing turns red under the pointer.
        public Button Clickable(GameObject node, Color fill, Action clicked)
        {
            Box(node, fill, Color.clear);
            return Hoverable(node, clicked);
        }

        // A list group's header: a pill that takes clicks, its hover glow the same shape.
        public Button Pill(GameObject node, Color fill, Action clicked)
        {
            Sliced(node, _shapes.Pill, fill).pixelsPerUnitMultiplier = Sizes.PillCornerScale;
            Button button = Hoverable(node, clicked);
            var glow = (Image)button.targetGraphic;
            glow.sprite = _shapes.Pill;
            glow.pixelsPerUnitMultiplier = Sizes.PillCornerScale;
            return button;
        }

        public Button Hoverable(GameObject node, Action clicked)
        {
            GameObject glow = Node("Hover", node.transform);
            Stretch((RectTransform)glow.transform, 0f);
            glow.AddComponent<LayoutElement>().ignoreLayout = true;
            Image overlay = Sliced(glow, _shapes.Rounded, Color.white);
            var button = node.AddComponent<Button>();
            button.targetGraphic = overlay;
            button.colors = new ColorBlock
            {
                normalColor = Color.clear, highlightedColor = Palette.Hover, pressedColor = Pressed, selectedColor = Color.clear,
                disabledColor = Color.clear, colorMultiplier = 1f, fadeDuration = 0f,
            };
            if (clicked != null) Listen(button.onClick, () => clicked());
            return button;
        }

        // An invisible area that only takes clicks, with no hover: the open dropdown's catcher covers the whole window and must not light it up.
        public void Blocker(GameObject node, Action clicked)
        {
            Image catcher = node.AddComponent<Image>();
            catcher.color = Color.clear;
            var button = node.AddComponent<Button>();
            button.targetGraphic = catcher;
            button.transition = Selectable.Transition.None;
            Listen(button.onClick, () => clicked());
        }

        // Committed on enter or leaving the field, never per keystroke. The caller sets the starting text.
        public TMP_InputField Field(Transform parent, string placeholder, Action<string> committed)
        {
            GameObject node = Node("Field", parent);
            Box(node, Palette.Raised, Palette.Line);
            Size(node, 0f, Sizes.Control).flexibleWidth = 1f;
            var field = node.AddComponent<TMP_InputField>();
            BuildTextArea(field, placeholder);
            if (committed != null) Listen(field.onEndEdit, v => committed(v));
            return field;
        }

        // Every keystroke, for a field that shows matches while the player types; the field itself is never rebuilt by it.
        public void Typed(TMP_InputField field, Action<string> typed) => Listen(field.onValueChanged, v => typed(v));

        // Enter alone, where leaving the field must not act.
        public void Submitted(TMP_InputField field, Action<string> submitted) => Listen(field.onSubmit, v => submitted(v));

        // A rounded toggle sized to its label, in AccentFill while on: the spec's Primary marks it on.
        public void Chip(Transform parent, ButtonSpec spec, float height)
        {
            GameObject node = Node("Chip", parent);
            TextMeshProUGUI text = Text(node.transform, spec.Label, (spec.Primary ? TextStyle.Small : TextStyle.SmallDim).Aligned(TextAlignmentOptions.Center));
            Stretch(text.rectTransform, 0f);
            Size(node, text.GetPreferredValues(spec.Label).x + ChipPadding, height);
            Clickable(node, spec.Primary ? Palette.AccentFill : Palette.Raised, spec.Clicked);
        }

        // A dropdown's face: an optional color swatch, the value (Dim while it is the setting's default), and a chevron on the right.
        public ChoiceFace DropdownFace(GameObject face, Action clicked)
        {
            Box(face, Palette.Raised, Palette.Line);
            Hoverable(face, clicked);
            GameObject swatch = Node("Swatch", face.transform);
            Image chip = Sliced(swatch, _shapes.Rounded, Color.clear);
            chip.raycastTarget = false;
            chip.pixelsPerUnitMultiplier = Sizes.SwatchCornerScale;
            var chipRect = (RectTransform)swatch.transform;
            chipRect.anchorMin = chipRect.anchorMax = chipRect.pivot = new Vector2(0f, Half);
            chipRect.sizeDelta = new Vector2(Sizes.Swatch, Sizes.Swatch);
            chipRect.anchoredPosition = new Vector2(Sizes.FaceInset, 0f);
            TextMeshProUGUI value = Text(face.transform, string.Empty, TextStyle.Body);
            Stretch(value.rectTransform, 0f);
            value.rectTransform.offsetMax = new Vector2(-(CaretRight + CaretSize + TextInset), 0f);
            Caret(face.transform);
            return new ChoiceFace(value, chip);
        }

        // The mockup's "slider with value": a round thumb on a thin Line track, the value in a bubble riding above it, and the ends below.
        public Slider ValueSlider(Transform parent, SliderSpec spec)
        {
            GameObject wrap = Node("ValueSlider", parent);
            Column(wrap, Sizes.BubbleGap, new RectOffset(0, 0, (int)Sizes.SliderMargin, (int)Sizes.SliderMargin));
            Size(wrap, 0f, 0f).flexibleWidth = 1f;
            Size(parent.gameObject, 0f, Sizes.ValueSlider);
            GameObject lane = Node("Lane", wrap.transform);
            Size(lane, 0f, Sizes.BubbleLane);
            Bubble bubble = BuildBubble(lane.transform);
            Slider slider = BuildSlider(wrap.transform, spec.Range);
            Ends(wrap.transform, spec.Range);
            slider.SetValueWithoutNotify(spec.Start);
            bubble.Show(slider.normalizedValue, spec.Describe(slider.value));
            Listen(slider.onValueChanged, _ => Slid(slider, bubble, spec));
            return slider;
        }

        // A slider with no bubble or ends, for a row that shows its value in its own number box; the spec's Changed gets each snapped value while dragging.
        // It sizes itself for a row: a slider with no layout size keeps uGUI's 100 by 100 default, and its thumb grows to match.
        public Slider PlainSlider(Transform parent, SliderSpec spec)
        {
            Slider slider = BuildSlider(parent, spec.Range);
            LayoutElement size = Size(slider.gameObject, PlainSliderMin, Sizes.Thumb);
            size.minWidth = PlainSliderMin;
            size.flexibleWidth = 1f;
            slider.SetValueWithoutNotify(spec.Start);
            Listen(slider.onValueChanged, value =>
            {
                float snapped = (float)spec.Range.Snap(value);
                if (!Mathf.Approximately(snapped, value)) slider.SetValueWithoutNotify(snapped);
                spec.Changed(snapped);
            });
            return slider;
        }

        // The thumb jumps along the option's step, so the bubble and the rc only ever see a value the step allows.
        private static void Slid(Slider slider, Bubble bubble, SliderSpec spec)
        {
            float snapped = (float)spec.Range.Snap(slider.value);
            if (!Mathf.Approximately(snapped, slider.value)) slider.SetValueWithoutNotify(snapped);
            bubble.Show(slider.normalizedValue, spec.Describe(snapped));
            spec.Changed(snapped);
        }

        // A pill switch with a round knob and the word beside it, so the state never rests on color (holdfast-ui-design).
        public void Switch(Transform parent, bool on, Action<bool> changed)
        {
            SwitchParts parts = BuildSwitch(parent);
            var button = parts.Track.gameObject.AddComponent<Button>();
            button.targetGraphic = parts.Track;
            button.transition = Selectable.Transition.None;
            bool state = on;
            parts.Show(state);
            Listen(button.onClick, () =>
            {
                state = !state;
                parts.Show(state);
                changed?.Invoke(state);
            });
        }

        public VerticalLayoutGroup Column(GameObject node, float spacing, RectOffset padding = null)
        {
            var group = node.AddComponent<VerticalLayoutGroup>();
            group.spacing = spacing;
            group.padding = padding ?? new RectOffset();
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            return group;
        }

        public HorizontalLayoutGroup Row(GameObject node, float spacing, RectOffset padding = null)
        {
            var group = node.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.padding = padding ?? new RectOffset();
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            group.childAlignment = TextAnchor.MiddleLeft;
            return group;
        }

        public static RectOffset Even(float padding) => new((int)padding, (int)padding, (int)padding, (int)padding);

        // A zero leaves that axis to the layout; a zero width is only right with flexibleWidth set too.
        // A set height never grows: a group forcing its children's height reports itself flexible, and its parent would hand it the spare room.
        public static LayoutElement Size(GameObject node, float width, float height)
        {
            LayoutElement element = node.GetComponent<LayoutElement>();
            if (element == null) element = node.AddComponent<LayoutElement>();
            if (width > 0f) element.preferredWidth = element.minWidth = width;
            if (height > 0f)
            {
                element.preferredHeight = element.minHeight = height;
                element.flexibleHeight = 0f;
            }
            return element;
        }

        public static RectTransform Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            return rect;
        }

        // Full height, inset only at the sides.
        public static RectTransform Inset(RectTransform rect, float sides)
        {
            Stretch(rect, 0f);
            rect.offsetMin = new Vector2(sides, 0f);
            rect.offsetMax = new Vector2(-sides, 0f);
            return rect;
        }

        private static Image Sliced(GameObject node, Sprite sprite, Color color)
        {
            Image image = node.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        // TMP makes its caret in OnEnable, which ran inside AddComponent before the text existed, so the field is enabled again once it has its text.
        private void BuildTextArea(TMP_InputField field, string placeholder)
        {
            GameObject area = Node("Area", field.transform);
            RectTransform areaRect = Inset(area.GetComponent<RectTransform>(), TextInset);
            area.AddComponent<RectMask2D>();
            TextMeshProUGUI hint = Text(area.transform, placeholder, TextStyle.BodyDim);
            Stretch(hint.rectTransform, 0f);
            TextMeshProUGUI value = Text(area.transform, string.Empty, TextStyle.Body);
            Stretch(value.rectTransform, 0f);
            field.textViewport = areaRect;
            field.textComponent = value;
            field.placeholder = hint;
            field.customCaretColor = true;
            field.caretColor = Palette.Ink;
            field.caretWidth = CaretWidth;
            field.selectionColor = Palette.Selection;
            field.enabled = false;
            field.enabled = true;
        }

        private void Caret(Transform face)
        {
            RectTransform rect = Chevron(face, CaretTurn);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, Half);
            rect.anchoredPosition = new Vector2(-CaretRight, CaretStroke);
        }

        // Two short strokes meeting at a corner, since the font carries no promise of an arrow glyph.
        // Turned by CaretTurn the corner points right, as the dropdown faces show it in game; turned the other way it points down.
        private RectTransform Chevron(Transform parent, float turn)
        {
            GameObject caret = Node("Caret", parent);
            caret.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)caret.transform;
            rect.sizeDelta = new Vector2(CaretSize, CaretSize);
            rect.localEulerAngles = new Vector3(0f, 0f, turn);
            Stroke(caret.transform, new Vector2(1f, 0f), new Vector2(CaretStroke, CaretSize));
            Stroke(caret.transform, Vector2.zero, new Vector2(CaretSize, CaretStroke));
            return rect;
        }

        private void Stroke(Transform caret, Vector2 corner, Vector2 size)
        {
            GameObject stroke = Node("Stroke", caret);
            var rect = (RectTransform)stroke.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.sizeDelta = size;
            Image image = stroke.AddComponent<Image>();
            image.color = Palette.Dim;
            image.raycastTarget = false;
        }

        private Bubble BuildBubble(Transform lane)
        {
            GameObject node = Node("Bubble", lane);
            Box(node, Palette.AccentFill, Color.clear).raycastTarget = false;
            Row(node, 0f, new RectOffset((int)Sizes.BubblePad, (int)Sizes.BubblePad, 0, 0));
            node.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rect = (RectTransform)node.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.sizeDelta = Vector2.zero;
            return new Bubble(rect, Text(node.transform, string.Empty, TextStyle.Small));
        }

        // The thumb's area is as tall as the thumb, so the Slider's own vertical stretch leaves it round.
        private Slider BuildSlider(Transform wrap, NumberRange range)
        {
            GameObject node = Node("Slider", wrap);
            Size(node, 0f, Sizes.Thumb);
            var slider = node.AddComponent<Slider>();
            BuildTrack(node.transform);
            GameObject area = Node("Thumbs", node.transform);
            Inset((RectTransform)area.transform, Sizes.Thumb * Half);
            GameObject thumb = Node("Thumb", area.transform);
            slider.targetGraphic = Sliced(thumb, _shapes.Pill, Palette.Ink);
            slider.handleRect = (RectTransform)thumb.transform;
            slider.handleRect.sizeDelta = new Vector2(Sizes.Thumb, 0f);
            slider.minValue = (float)range.Min;
            slider.maxValue = (float)range.Max;
            slider.wholeNumbers = range.IsWhole;
            return slider;
        }

        private void BuildTrack(Transform slider)
        {
            GameObject track = Node("Track", slider);
            Sliced(track, _shapes.Pill, Palette.Line);
            var rect = (RectTransform)track.transform;
            rect.anchorMin = new Vector2(0f, Half);
            rect.anchorMax = new Vector2(1f, Half);
            rect.sizeDelta = new Vector2(0f, Sizes.Track);
        }

        private void Ends(Transform wrap, NumberRange range)
        {
            GameObject node = Node("Ends", wrap);
            Size(node, 0f, Sizes.EndsHeight);
            var style = new TextStyle(Sizes.Tiny, Palette.Faint);
            Stretch(Text(node.transform, NumberText.Of(range.Min), style).rectTransform, 0f);
            Stretch(Text(node.transform, NumberText.Of(range.Max), style.Aligned(TextAlignmentOptions.MidlineRight)).rectTransform, 0f);
        }

        private SwitchParts BuildSwitch(Transform parent)
        {
            GameObject row = Node("SwitchRow", parent);
            Row(row, Sizes.Gap);
            GameObject track = Node("Switch", row.transform);
            Size(track, SwitchWidth, SwitchHeight);
            return new SwitchParts
            {
                Track = Sliced(track, _shapes.Pill, Palette.Line), Knob = Sliced(Node("Knob", track.transform), _shapes.Pill, Palette.Dim),
                Word = Text(row.transform, string.Empty, TextStyle.SmallDim),
            };
        }

        private sealed class SwitchParts
        {
            public Image Track;
            public Image Knob;
            public TextMeshProUGUI Word;

            public void Show(bool on)
            {
                Track.color = on ? Palette.Accent : Palette.Line;
                Knob.color = on ? Palette.Ink : Palette.Dim;
                Word.text = on ? "On" : "Off";
                var rect = (RectTransform)Knob.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(on ? 1f : 0f, Half);
                rect.sizeDelta = new Vector2(KnobSize, KnobSize);
                rect.anchoredPosition = new Vector2(on ? -KnobInset : KnobInset, 0f);
            }
        }

        // Rides above the thumb's center, which travels from half a thumb in from the left end to half a thumb in from the right.
        private sealed class Bubble
        {
            private readonly RectTransform _rect;
            private readonly TextMeshProUGUI _text;

            public Bubble(RectTransform rect, TextMeshProUGUI text)
            {
                _rect = rect;
                _text = text;
            }

            public void Show(float fraction, string text)
            {
                _text.text = text;
                _rect.anchorMin = new Vector2(fraction, 0f);
                _rect.anchorMax = new Vector2(fraction, 1f);
                _rect.pivot = new Vector2(Half, Half);
                _rect.anchoredPosition = new Vector2(Sizes.Thumb * Half - fraction * Sizes.Thumb, 0f);
            }
        }

        private static void Release(List<UnityEventBase> events)
        {
            foreach (UnityEventBase unityEvent in events) unityEvent.RemoveAllListeners();
            events.Clear();
        }

        private void Listen(UnityEvent unityEvent, UnityAction action)
        {
            unityEvent.AddListener(action);
            (BuildingFrame ? _frameListened : _listened).Add(unityEvent);
        }

        private void Listen<T>(UnityEvent<T> unityEvent, UnityAction<T> action)
        {
            unityEvent.AddListener(action);
            (BuildingFrame ? _frameListened : _listened).Add(unityEvent);
        }
    }
}
