using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    public enum CheckMark
    {
        Off,
        On,

        // Given by the group it inherits from, not here.
        Inherited,

        // Some of what is under it, not all.
        Partial,
    }

    // Every way to pick: a dropdown, joined segments for modes, chips that toggle, a switch, and a favorite's star.
    public sealed class Choices
    {
        private const float SegmentGap = 2f;
        private const float TogglePad = 24f;
        private const float SwitchWidth = 56f;
        private const float SwitchHeight = 28f;
        private const float KnobSize = 22f;
        private const float KnobInset = 3f;
        private const float CaretRight = 14f;
        private const float TextInset = 10f;
        private const float PinSlot = 24f;
        private const float PinStar = 18f;
        private const float Half = 0.5f;
        private const int TakenLeft = 12;
        private const int TakenRight = 6;
        private const float DropSize = 24f;
        private const string DropMark = "X";
        private const float CheckSize = 20f;
        private const float CheckInset = 5f;
        private const float CheckBar = 3f;

        // A part-ticked box's bar sits centered in it.
        private const float CheckBarInset = (CheckSize - CheckBar) * Half;

        private readonly KitParts _p;
        private readonly Popup _popup;

        public Choices(KitParts parts, Popup popup)
        {
            _p = parts;
            _popup = popup;
        }

        // A face showing the current choice (DropdownText), opening the shared popup; a pick shows on the face at once, before any redraw.
        public ChoiceFace Dropdown(Transform parent, PopupRequest request)
        {
            GameObject face = _p.Node("Dropdown", parent);
            LayoutElement size = KitParts.Size(face, request.Width, request.Height);
            if (request.Width <= 0f) size.flexibleWidth = 1f;
            ChoiceFace shown = Face(face, () =>
            {
                request.Opened?.Invoke();
                _popup.Open((RectTransform)face.transform, request);
            });
            Action<string> picked = request.Picked;
            request.Picked = value =>
            {
                request.Current = value;
                Show(shown, request);
                picked?.Invoke(value);
            };
            Show(shown, request);
            return shown;
        }

        public static void Show(ChoiceFace face, PopupRequest request)
        {
            (string label, bool isDefault) = DropdownText.Of(request);
            string current = request.Current ?? string.Empty;
            if (request.Strips.TryGetValue(current, out Color[] strip))
            {
                face.ShowStrip(label, isDefault, strip);
                return;
            }
            Color? swatch = request.Colors.TryGetValue(current, out Color color) ? color : null;
            face.Show(label, isDefault, swatch);
        }

        // A dropdown's face alone, for a control that fills its own list, as the arenas' face does: an optional swatch, the value, and a chevron.
        public ChoiceFace Face(GameObject face, Action clicked)
        {
            _p.Box(face, Palette.Raised, Palette.Line);
            _p.Hoverable(face, clicked);
            GameObject swatch = _p.Swatch(face.transform, Color.clear);
            Image chip = swatch.GetComponent<Image>();
            var chipRect = (RectTransform)swatch.transform;
            chipRect.anchorMin = chipRect.anchorMax = chipRect.pivot = new Vector2(0f, Half);
            chipRect.sizeDelta = new Vector2(Sizes.Swatch, Sizes.Swatch);
            chipRect.anchoredPosition = new Vector2(Sizes.FaceInset, 0f);
            TextMeshProUGUI value = _p.Text(face.transform, string.Empty, TextStyle.Body);
            KitParts.Stretch(value.rectTransform, 0f);
            value.rectTransform.offsetMax = new Vector2(-(CaretRight + Sizes.Caret + TextInset), 0f);
            RectTransform caret = _p.Chevron(face.transform, false);
            caret.anchorMin = caret.anchorMax = new Vector2(1f, Half);
            caret.anchoredPosition = new Vector2(-(CaretRight + Sizes.Caret * Half), 0f);
            return new ChoiceFace(value, chip) { Strip = StripSlot(face.transform), Parts = _p };
        }

        // The face's place for a theme strip, filled when the picked choice has one.
        private Transform StripSlot(Transform face)
        {
            GameObject slot = _p.Node("StripSlot", face);
            var rect = (RectTransform)slot.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, Half);
            rect.anchoredPosition = new Vector2(Sizes.FaceInset, 0f);
            slot.AddComponent<LayoutElement>().ignoreLayout = true;
            _p.Row(slot, 0f).childForceExpandWidth = false;
            return slot.transform;
        }

        // Buttons joined edge to edge, rounded only on the outer ends, the one that is on underlined in Accent: a tab's modes.
        // A spec's Primary marks the segment that is on.
        public GameObject Segments(Transform parent, IReadOnlyList<ButtonSpec> specs) => Joined(parent, specs, ("Segments", "Segment"));

        // A tab's sections: drawn as segments, but named for L2 and R2 to find, with the Picked marker on the one that is on.
        public GameObject Sections(Transform parent, IReadOnlyList<ButtonSpec> specs)
        {
            GameObject group = Joined(parent, specs, (KitNames.Sections, KitNames.Section));
            for (int i = 0; i < specs.Count; i++)
                if (specs[i].Primary) _p.Overlay(KitNames.Picked, group.transform.GetChild(i));
            return group;
        }

        private GameObject Joined(Transform parent, IReadOnlyList<ButtonSpec> specs, (string Group, string Item) names)
        {
            GameObject group = _p.Node(names.Group, parent);
            _p.Row(group, SegmentGap).childAlignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < specs.Count; i++) Segment(group.transform, specs[i], (names.Item, SegmentEnds(i, specs.Count)));
            return group;
        }

        public static Corners SegmentEnds(int index, int count) =>
            (index == 0 ? Corners.TopLeft | Corners.BottomLeft : Corners.None) | (index == count - 1 ? Corners.TopRight | Corners.BottomRight : Corners.None);

        private void Segment(Transform group, ButtonSpec spec, (string Name, Corners Ends) shape)
        {
            GameObject node = Toggle(group, spec, (shape.Name, Sizes.Segment));
            _p.Round(node, shape.Ends);
            if (spec.Primary) _p.Strip(node.transform, Palette.Accent, (Side.Bottom, Sizes.Underline));
        }

        // A rounded toggle sized to its label, in AccentFill while on: the spec's Primary marks it on.
        public GameObject Chip(Transform parent, ButtonSpec spec) => Toggle(parent, spec, ("Chip", Sizes.Chip));

        // A segment's and a chip's shared body: the label sized with its padding, AccentFill while on, Raised while off.
        private GameObject Toggle(Transform parent, ButtonSpec spec, (string Name, float Height) shape)
        {
            GameObject node = _p.Node(shape.Name, parent);
            TextMeshProUGUI text = _p.Text(node.transform, spec.Label, (spec.Primary ? TextStyle.Small : TextStyle.SmallDim).Aligned(TextAlignmentOptions.Center));
            KitParts.Stretch(text.rectTransform, 0f);
            KitParts.Size(node, KitParts.WidthOf(text, spec.Label) + TogglePad, shape.Height);
            _p.Clickable(node, spec.Primary ? Palette.AccentFill : Palette.Raised, spec.Clicked);
            return node;
        }

        // Chips that wrap onto new lines inside width, since uGUI has no wrapping layout group (Ryan, 2026-12-09: no text under 16, so a long set wraps).
        public Flow Chips(Transform parent, IReadOnlyList<ButtonSpec> specs, float width)
        {
            var flow = new Flow(_p, parent, width) { LineHeight = Sizes.Chip };
            foreach (ButtonSpec spec in specs) flow.Add(Chip(flow.Box, spec));
            return flow;
        }

        // A picked value as a pill in AccentFill, with an X that lets go of it: the player a command acts on, a form's player.
        public GameObject Taken(Transform parent, string label, Action drop)
        {
            GameObject chip = _p.Node("Taken", parent);
            KitParts.Size(chip, 0f, Sizes.Segment);
            _p.PillButton(chip, Palette.AccentFill, null).interactable = false;
            _p.Row(chip, Sizes.Gap, new RectOffset(TakenLeft, TakenRight, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            _p.Text(chip.transform, label, TextStyle.Small.Strong());
            GameObject x = _p.Node("Drop", chip.transform);
            KitParts.Size(x, DropSize, DropSize);
            _p.Clickable(x, Color.clear, drop);
            KitParts.Stretch(_p.Text(x.transform, DropMark, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Center)).rectTransform, 0f);
            return chip;
        }

        // A tick box: Accent while on, ringed with an Accent square inside while inherited, an Accent bar while part of it is on; the words beside it say what it is.
        public GameObject Check(Transform parent, CheckMark mark, Action toggled)
        {
            GameObject box = _p.Node("Tick", parent);
            KitParts.Size(box, CheckSize, CheckSize);
            _p.Box(box, mark == CheckMark.On ? Palette.Accent : Color.clear, mark == CheckMark.Off ? Palette.Dim : Palette.Accent);
            if (mark == CheckMark.Inherited) Inside(box.transform, (CheckInset, CheckInset));
            if (mark == CheckMark.Partial) Inside(box.transform, (CheckInset, CheckBarInset));
            if (toggled != null) _p.Hoverable(box, toggled);
            return box;
        }

        // A row that is one tick and its words, the whole row taking the click.
        public void CheckRow(Transform parent, string label, (bool On, Action Toggled) check)
        {
            GameObject row = _p.Node("Check", parent);
            KitParts.Size(row, 0f, Sizes.Row);
            _p.Clickable(row, Color.clear, check.Toggled);
            _p.Row(row, Sizes.Gap + Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            Check(row.transform, check.On ? CheckMark.On : CheckMark.Off, null);
            KitParts.Grow(_p.Text(row.transform, label, TextStyle.Body).gameObject, Sizes.Row);
        }

        private void Inside(Transform box, (float Sides, float Ends) inset)
        {
            GameObject mark = _p.Overlay("Mark", box);
            var rect = (RectTransform)mark.transform;
            rect.offsetMin = new Vector2(inset.Sides, inset.Ends);
            rect.offsetMax = new Vector2(-inset.Sides, -inset.Ends);
            Image image = mark.AddComponent<Image>();
            image.color = Palette.Accent;
            image.raycastTarget = false;
        }

        // A pill switch with a round knob and the word beside it, so the state never rests on color (holdfast-ui-design).
        public void Switch(Transform parent, bool on, Action<bool> changed)
        {
            (Image Track, Image Knob, TextMeshProUGUI Word) parts = BuildSwitch(parent);
            var button = parts.Track.gameObject.AddComponent<Button>();
            button.targetGraphic = parts.Track;
            button.transition = Selectable.Transition.None;
            bool state = on;
            ShowSwitch(parts, state);
            _p.Listen(button.onClick, () =>
            {
                state = !state;
                ShowSwitch(parts, state);
                changed?.Invoke(state);
            });
        }

        private (Image Track, Image Knob, TextMeshProUGUI Word) BuildSwitch(Transform parent)
        {
            GameObject row = _p.Node("SwitchRow", parent);
            _p.Row(row, Sizes.Gap);
            GameObject track = _p.Node("Switch", row.transform);
            KitParts.Size(track, SwitchWidth, SwitchHeight);
            Image fill = _p.Fill(track, _p.Shapes.Pill, Palette.Line);
            Image knob = _p.Fill(_p.Node("Knob", track.transform), _p.Shapes.Pill, Palette.Dim);
            return (fill, knob, _p.Text(row.transform, string.Empty, TextStyle.SmallDim));
        }

        private static void ShowSwitch((Image Track, Image Knob, TextMeshProUGUI Word) parts, bool on)
        {
            parts.Track.color = on ? Palette.Accent : Palette.Line;
            parts.Knob.color = on ? Palette.Ink : Palette.Dim;
            parts.Word.text = on ? "On" : "Off";
            var rect = (RectTransform)parts.Knob.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(on ? 1f : 0f, Half);
            rect.sizeDelta = new Vector2(KnobSize, KnobSize);
            rect.anchoredPosition = new Vector2(on ? -KnobInset : KnobInset, 0f);
        }

        // A favorite's mark: a Dim star outline while off, a filled Gold star while on, in a square that takes the click.
        // The game's font has no star glyph.
        public void Pin(Transform parent, bool on, Action clicked)
        {
            GameObject slot = _p.Node(KitNames.Pin, parent);
            KitParts.Size(slot, PinSlot, PinSlot);
            _p.Clickable(slot, Color.clear, clicked);
            GameObject star = _p.Node("Star", slot.transform);
            KitParts.Centered((RectTransform)star.transform, new Vector2(PinStar, PinStar));
            Image image = star.AddComponent<Image>();
            image.sprite = _p.Shapes.Star(on);
            image.color = on ? Palette.Gold : Palette.Dim;
            image.raycastTarget = false;
        }
    }
}
