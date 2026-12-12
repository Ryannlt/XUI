using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    public enum Side
    {
        Top,
        Bottom,
        Left,
    }

    // What every kit element is built from, drawn to the agreed mockups' CSS: nodes, rounded boxes, text, hover overlays, scrolling and layout.
    // Layout groups size rows to their content; nothing is measured by hand.
    // A label is only ever inset sideways: TMP hides a whole line whose box is shorter than the line, which once blanked every button and number box.
    public sealed class KitParts
    {
        private const float Half = 0.5f;
        private const int MaxWidths = 1024;
        private const float ScrollStep = 40f;
        private const float QuarterTurn = -90f;

        // The mockup's hover is white at 6% over the row, and a press a little more.
        private static readonly Color Pressed = new(1f, 1f, 1f, 0.1f);

        private static readonly Dictionary<string, float> Widths = new();
        private readonly List<UnityEventBase> _listened = new();
        private readonly List<UnityEventBase> _frameListened = new();
        private readonly Dictionary<GameObject, PlaneSpec> _planes = new();

        public KitParts(Shapes shapes, Fonts fonts, string prefix)
        {
            Shapes = shapes;
            Fonts = fonts;
            Prefix = prefix;
        }

        public string Prefix { get; }

        public Shapes Shapes { get; }

        public Fonts Fonts { get; }

        // While true, new listeners belong to the window's frame, which lives until the panel is disposed, not to content rebuilt on every change.
        public bool BuildingFrame { get; set; }

        // Every uGUI listener the kit adds is remembered and removed before its control is destroyed (HF0010).
        public void ReleaseContentListeners()
        {
            Release(_listened);
            _planes.Clear();
        }

        // Marks a control the pad can grab and steer both ways; the registry lives as long as the content it belongs to.
        public void Plane(GameObject control, PlaneSpec spec) => _planes[control] = spec;

        public bool TryPlaneOf(GameObject control, out PlaneSpec spec)
        {
            spec = null;
            return control != null && _planes.TryGetValue(control, out spec);
        }

        public void ReleaseAllListeners()
        {
            Release(_listened);
            Release(_frameListened);
            _planes.Clear();
        }

        public GameObject Node(string name, Transform parent)
        {
            var node = new GameObject(Prefix + name);
            node.AddComponent<RectTransform>();
            node.transform.SetParent(parent, false);
            return node;
        }

        // The kit's one test for where content sits: a container whose layout pads its left side (a padded column, a form, an inset) holds content flush, anything else is edge to edge.
        // Headings and module blocks both ask it, so a heading, a note and a bar line up the same way in every container.
        public static bool IsPadded(Transform container)
        {
            var layout = container.GetComponent<LayoutGroup>();
            return layout != null && layout.padding.left > 0;
        }

        public void Pickable(GameObject node, bool picked, Action clicked)
        {
            Clickable(node, picked ? Palette.Raised : Color.clear, clicked);
            if (picked) Overlay(KitNames.Picked, node.transform);
        }

        // A node outside the layout, stretched over its parent: borders, hover glows, underlines and markers.
        public GameObject Overlay(string name, Transform parent)
        {
            GameObject node = Node(name, parent);
            node.AddComponent<LayoutElement>().ignoreLayout = true;
            Stretch((RectTransform)node.transform, 0f);
            return node;
        }

        // A rounded fill, with a 1 px border over it when border has any alpha.
        public Image Box(GameObject node, Color fill, Color border)
        {
            Image image = Fill(node, Shapes.Rounded, fill);
            // A clear fill (an unpicked row) sends no quad to the canvas until a color is set on it.
            image.canvasRenderer.cullTransparentMesh = fill.a <= 0f;
            if (border.a > 0f) Border(node.transform, border);
            return image;
        }

        // Rounds only the given corners of a node's box, as joined segments need.
        public void Round(GameObject node, Corners corners) => node.GetComponent<Image>().sprite = Shapes.Fill(corners);

        // A part of the window's frame: Window fill and a Dim border, rounded only at the corners asked for.
        public void Frame(GameObject node, Corners corners)
        {
            Fill(node, Shapes.Fill(corners), Palette.Window);
            Border(node.transform, Palette.Dim, corners);
        }

        public Image Border(Transform parent, Color color, Corners corners = Corners.All)
        {
            Image image = Fill(Overlay("Border", parent), Shapes.Border(corners), color);
            image.raycastTarget = false;
            return image;
        }

        // A straight 1 px line along one side of its parent, as the mockup's single-side borders.
        public void Edge(Transform parent, Color color, Side side) => Strip(parent, color, (side, Sizes.Border));

        // A straight band of a given thickness along one side of its parent: an edge, an underline, a row's stripe.
        public void Strip(Transform parent, Color color, (Side Side, float Thickness) band)
        {
            bool vertical = band.Side == Side.Left;
            float at = band.Side == Side.Top ? 1f : 0f;
            GameObject line = Node("Edge", parent);
            var rect = (RectTransform)line.transform;
            rect.anchorMin = vertical ? new Vector2(at, 0f) : new Vector2(0f, at);
            rect.anchorMax = vertical ? new Vector2(at, 1f) : new Vector2(1f, at);
            rect.pivot = new Vector2(vertical ? at : Half, vertical ? Half : at);
            rect.sizeDelta = vertical ? new Vector2(band.Thickness, 0f) : new Vector2(0f, band.Thickness);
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
            label.richText = style.Marked;
            label.raycastTarget = false;
            Fonts.Apply(label, style.Bold);
            return label;
        }

        // Rows redraw whole on every change, so each word is measured once per font, size, weight and markup, not once per row.
        // The key is a string, since the IL2CPP game build may lack a tuple-keyed dictionary the game itself never used.
        public static float WidthOf(TextMeshProUGUI label, string text)
        {
            string words = text ?? string.Empty;
            string key = $"{(label.font != null ? label.font.GetInstanceID() : 0)}|{label.fontSize}|{(int)label.fontStyle}|{label.richText}|{words}";
            if (Widths.TryGetValue(key, out float width)) return width;

            if (Widths.Count >= MaxWidths) Widths.Clear();
            width = label.GetPreferredValues(words).x;
            Widths[key] = width;
            return width;
        }

        // A word as wide as itself, so what follows it in a row sits right after it.
        public TextMeshProUGUI Fitted(Transform parent, string text, (TextStyle Style, float Height) look)
        {
            TextMeshProUGUI label = Text(parent, text, look.Style);
            Size(label.gameObject, WidthOf(label, label.text), look.Height);
            return label;
        }

        // A unit after a number, at least the house unit width and wider for a longer word.
        public void Unit(Transform parent, string unit)
        {
            TextMeshProUGUI text = Text(parent, unit, TextStyle.SmallDim);
            Size(text.gameObject, Mathf.Max(Sizes.Unit, WidthOf(text, unit)), Sizes.Control);
        }

        // A round status dot: online in Groups, Live in Logs.
        public Image Dot(Transform parent, Color color)
        {
            GameObject dot = Node("Dot", parent);
            Size(dot, Sizes.Dot, Sizes.Dot);
            Image fill = Box(dot, color, Color.clear);
            fill.raycastTarget = false;
            fill.pixelsPerUnitMultiplier = Sizes.Corner / (Sizes.Dot * Half);
            return fill;
        }

        // Help, descriptions and labels that may run long wrap instead of being cut.
        public TextMeshProUGUI Paragraph(Transform parent, string text, TextStyle style)
        {
            TextMeshProUGUI label = Text(parent, text, style.Aligned(TextAlignmentOptions.TopLeft));
            label.enableWordWrapping = true;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        public Image Fill(GameObject node, Sprite sprite, Color color)
        {
            Image image = node.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        // A row, tab or face that takes clicks: its own fill stays as given, and a white overlay shows hover and press, so nothing turns red under the pointer.
        public Button Clickable(GameObject node, Color fill, Action clicked)
        {
            Box(node, fill, Color.clear);
            return Hoverable(node, clicked);
        }

        // A pill that takes clicks, its hover glow the same shape.
        public Button PillButton(GameObject node, Color fill, Action clicked)
        {
            Fill(node, Shapes.Pill, fill).pixelsPerUnitMultiplier = Sizes.PillCornerScale;
            Button button = Hoverable(node, clicked);
            var glow = (Image)button.targetGraphic;
            glow.sprite = Shapes.Pill;
            glow.pixelsPerUnitMultiplier = Sizes.PillCornerScale;
            return button;
        }

        public Button Hoverable(GameObject node, Action clicked)
        {
            Image overlay = Fill(Overlay("Hover", node.transform), Shapes.Rounded, Color.white);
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

        // Padding with one value for both sides and one for top and bottom.
        public static RectOffset Sides(float sides, float ends) => new((int)sides, (int)sides, (int)ends, (int)ends);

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

        // Takes whatever width its row has left.
        public static LayoutElement Grow(GameObject node, float height = 0f)
        {
            LayoutElement element = Size(node, 0f, height);
            element.flexibleWidth = 1f;
            return element;
        }

        // Shares its row by weight whatever it holds: a layout group gives each child at least its min before sharing the rest.
        public static LayoutElement Share(GameObject node, float weight, float height = 0f)
        {
            LayoutElement element = Size(node, 0f, height);
            element.minWidth = 0f;
            element.preferredWidth = 0f;
            element.flexibleWidth = weight;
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

        // A node of a fixed size at the center of its parent, outside the layout.
        public static RectTransform Centered(RectTransform rect, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(Half, Half);
            rect.sizeDelta = size;
            return rect;
        }

        // Runs when the pointer comes onto the node, and when the pad selects a control in it: a row's help, a button's caption.
        public static void OnHover(GameObject node, Action entered) => node.AddComponent<Xui.Shared.Panel.View.PointerRelay>().Entered = entered;

        public static void OnLand(GameObject node, Action landed) => node.AddComponent<Xui.Shared.Panel.View.PointerRelay>().Landed = landed;

        // A small rounded chip of a color: an arena's or a faction's.
        // A few colors side by side, each a narrow swatch outlined in Dim so a dark one still shows on a dark face: a theme at a glance.
        public GameObject ColorStrip(Transform parent, IReadOnlyList<Color> colors)
        {
            GameObject strip = Node("Strip", parent);
            Size(strip, StripWidth(colors.Count), Sizes.Swatch);
            Row(strip, Sizes.StripGap).childForceExpandWidth = false;
            foreach (Color color in colors)
            {
                GameObject bar = Node("Bar", strip.transform);
                Size(bar, Sizes.StripBar, Sizes.Swatch);
                Image chip = Box(bar, color, Color.clear);
                chip.raycastTarget = false;
                chip.pixelsPerUnitMultiplier = Sizes.SwatchCornerScale * Sizes.StripCornerScale;
                Border(bar.transform, Palette.Dim).pixelsPerUnitMultiplier = chip.pixelsPerUnitMultiplier;
            }
            return strip;
        }

        public static float StripWidth(int count) => count <= 0 ? 0f : count * Sizes.StripBar + (count - 1) * Sizes.StripGap;

        public GameObject Swatch(Transform parent, Color color)
        {
            GameObject swatch = Node("Swatch", parent);
            Size(swatch, Sizes.Swatch, Sizes.Swatch);
            Image chip = Box(swatch, color, Color.clear);
            chip.raycastTarget = false;
            chip.pixelsPerUnitMultiplier = Sizes.SwatchCornerScale;
            return swatch;
        }

        // The game's sprite when it has one, else the swatch, else the letters in a Line-bordered box.
        public GameObject Icon(Transform parent, IconSpec icon)
        {
            if (icon.Sprite == null && icon.Swatch.HasValue) return Swatch(parent, icon.Swatch.Value);

            GameObject node = Node("Icon", parent);
            Size(node, Sizes.Icon, Sizes.Icon);
            if (icon.Sprite != null)
            {
                Image image = node.AddComponent<Image>();
                image.sprite = icon.Sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                return node;
            }
            Box(node, Color.clear, Palette.Line);
            Stretch(Text(node.transform, icon.Letters, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Center)).rectTransform, 0f);
            return node;
        }

        // The house arrow, a drawn ">" since the font carries no promise of an arrow glyph: pointing right, or down when open.
        // It sits centered on its own node, so every face, pill and fold mark places it the same way.
        public RectTransform Chevron(Transform parent, bool down)
        {
            GameObject caret = Node("Caret", parent);
            caret.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = Centered((RectTransform)caret.transform, new Vector2(Sizes.Caret, Sizes.Caret));
            rect.localEulerAngles = new Vector3(0f, 0f, down ? QuarterTurn : 0f);
            Image image = caret.AddComponent<Image>();
            image.sprite = Shapes.Chevron;
            image.color = Palette.Dim;
            image.raycastTarget = false;
            return rect;
        }

        public void Listen(UnityEvent unityEvent, UnityAction action)
        {
            unityEvent.AddListener(action);
            (BuildingFrame ? _frameListened : _listened).Add(unityEvent);
        }

        public void Listen<T>(UnityEvent<T> unityEvent, UnityAction<T> action)
        {
            unityEvent.AddListener(action);
            (BuildingFrame ? _frameListened : _listened).Add(unityEvent);
        }

        private static void Release(List<UnityEventBase> events)
        {
            foreach (UnityEventBase unityEvent in events) unityEvent.RemoveAllListeners();
            events.Clear();
        }
    }
}
