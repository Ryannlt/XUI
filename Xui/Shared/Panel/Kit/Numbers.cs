using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    // Every number: the joined stepper for small counts, the slider with its value in a bubble, and the slider with a box (and unit) for values past its range.
    public sealed class Numbers
    {
        private const float Half = 0.5f;
        private const float PlainSliderMin = 160f;

        private readonly KitParts _p;
        private readonly Fields _fields;

        public Numbers(KitParts parts, Fields fields)
        {
            _p = parts;
            _fields = fields;
        }

        // Minus, the box and plus as one control: shared borders, only the outer corners rounded (Ryan, 2026-12-09).
        public TMP_InputField Stepper(Transform parent, StepperSpec spec)
        {
            GameObject stepper = _p.Node("Stepper", parent);
            _p.Row(stepper, -Sizes.Border);
            TMP_InputField box = null;
            void Nudge(int direction)
            {
                string value = spec.Next(box.text, direction);
                box.SetTextWithoutNotify(value);
                spec.Stepped(value);
            }
            Step(stepper.transform, ("-", Corners.TopLeft | Corners.BottomLeft), () => Nudge(-1));
            box = _fields.Number(stepper.transform, new BoxSpec(spec.Box.Text, spec.Box.Hint, spec.Box.Typed), Corners.None);
            Step(stepper.transform, ("+", Corners.TopRight | Corners.BottomRight), () => Nudge(1));
            if (spec.Box.Unit.Length > 0) _p.Unit(parent, spec.Box.Unit);
            return box;
        }

        // A whole count, stepped by the range's step and kept in it; a typed number is snapped the same way.
        public TMP_InputField Count(Transform parent, CountSpec spec)
        {
            NumberRange range = spec.Range;
            double Read(string text) => range.Snap(NumberText.TryRead(text, out double typed) ? typed : spec.Value);
            var box = new BoxSpec(range.Text(spec.Value), string.Empty, typed => spec.Changed(Read(typed)), spec.Unit);
            return Stepper(parent, new StepperSpec(box, (now, step) => range.Text(Read(now) + step * range.Step), stepped => spec.Changed(Read(stepped))));
        }

        private void Step(Transform stepper, (string Label, Corners Corners) end, System.Action clicked)
        {
            GameObject node = _p.Node("Step", stepper);
            KitParts.Size(node, Sizes.Control, Sizes.Control);
            _p.Fill(node, _p.Shapes.Fill(end.Corners), Palette.Raised);
            _p.Border(node.transform, Palette.Line, end.Corners);
            _p.Hoverable(node, clicked);
            KitParts.Stretch(_p.Text(node.transform, end.Label, TextStyle.Heading.Aligned(TextAlignmentOptions.Center)).rectTransform, 0f);
        }

        // The mockup's "slider with value": a round thumb on a thin Line track, the value in a bubble riding above it, and the ends below.
        public Slider Valued(Transform parent, SliderSpec spec)
        {
            GameObject wrap = _p.Node("ValueSlider", parent);
            _p.Column(wrap, Sizes.BubbleGap, new RectOffset(0, 0, (int)Sizes.SliderMargin, (int)Sizes.SliderMargin));
            KitParts.Grow(wrap);
            KitParts.Size(parent.gameObject, 0f, Sizes.ValueSlider);
            GameObject lane = _p.Node("Lane", wrap.transform);
            KitParts.Size(lane, 0f, Sizes.BubbleLane);
            Bubble bubble = BuildBubble(lane.transform);
            Slider slider = BuildSlider(wrap.transform, spec.Range);
            Ends(wrap.transform, spec.Range);
            slider.SetValueWithoutNotify(spec.Start);
            bubble.Show(slider.normalizedValue, spec.Describe(slider.value));
            _p.Listen(slider.onValueChanged, _ => Slid(slider, bubble, spec));
            return slider;
        }

        // A slider and a box beside it: the slider covers the common range, the box takes anything up to the hard maximum.
        // box.Typed gets what is typed, spec.Changed each snapped value while dragging, and the box follows the slider.
        // The slider follows a typed number only when the box shows the slider's own value; a box with Describe (a percent) leaves that to the owner's redraw.
        public Slider Boxed(Transform parent, SliderSpec spec, BoxSpec box)
        {
            Slider slider = BuildSlider(parent, spec.Range);
            LayoutElement size = KitParts.Size(slider.gameObject, PlainSliderMin, Sizes.Thumb);
            size.flexibleWidth = 1f;
            slider.SetValueWithoutNotify(spec.Start);
            TMP_InputField field = _fields.Number(parent, new BoxSpec(box.Text, box.Hint, typed =>
            {
                box.Typed?.Invoke(typed);
                if (spec.Describe == null && NumberText.TryRead(typed, out double value)) slider.SetValueWithoutNotify((float)value);
            }, box.Unit), Corners.All);
            _p.Listen(slider.onValueChanged, value =>
            {
                float snapped = SnapTo(slider, spec.Range);
                field.SetTextWithoutNotify(spec.Describe != null ? spec.Describe(snapped) : spec.Range.Text(snapped));
                spec.Changed(snapped);
            });
            return slider;
        }

        // The thumb jumps along the option's step, so the bubble and the rc only ever see a value the step allows.
        private static void Slid(Slider slider, Bubble bubble, SliderSpec spec)
        {
            float snapped = SnapTo(slider, spec.Range);
            bubble.Show(slider.normalizedValue, spec.Describe(snapped));
            spec.Changed(snapped);
        }

        // Puts the thumb on the range's step and returns where it landed.
        private static float SnapTo(Slider slider, NumberRange range)
        {
            float snapped = (float)range.Snap(slider.value);
            if (!Mathf.Approximately(snapped, slider.value)) slider.SetValueWithoutNotify(snapped);
            return snapped;
        }

        private Bubble BuildBubble(Transform lane)
        {
            GameObject node = _p.Node("Bubble", lane);
            _p.Box(node, Palette.AccentFill, Color.clear).raycastTarget = false;
            _p.Row(node, 0f, new RectOffset((int)Sizes.BubblePad, (int)Sizes.BubblePad, 0, 0));
            node.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rect = (RectTransform)node.transform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.sizeDelta = Vector2.zero;
            return new Bubble(rect, _p.Text(node.transform, string.Empty, TextStyle.Small));
        }

        // The thumb's area is as tall as the thumb, so the Slider's own vertical stretch leaves it round.
        private Slider BuildSlider(Transform wrap, NumberRange range)
        {
            GameObject node = _p.Node("Slider", wrap);
            KitParts.Size(node, 0f, Sizes.Thumb);
            var slider = node.AddComponent<Slider>();
            BuildTrack(node.transform);
            GameObject area = _p.Node("Thumbs", node.transform);
            KitParts.Inset((RectTransform)area.transform, Sizes.Thumb * Half);
            GameObject thumb = _p.Node("Thumb", area.transform);
            slider.targetGraphic = _p.Fill(thumb, _p.Shapes.Pill, Palette.Ink);
            slider.handleRect = (RectTransform)thumb.transform;
            slider.handleRect.sizeDelta = new Vector2(Sizes.Thumb, 0f);
            slider.minValue = (float)range.Min;
            slider.maxValue = (float)range.Max;
            slider.wholeNumbers = range.IsWhole;
            return slider;
        }

        private void BuildTrack(Transform slider)
        {
            GameObject track = _p.Node("Track", slider);
            _p.Fill(track, _p.Shapes.Pill, Palette.Line);
            var rect = (RectTransform)track.transform;
            rect.anchorMin = new Vector2(0f, Half);
            rect.anchorMax = new Vector2(1f, Half);
            rect.sizeDelta = new Vector2(0f, Sizes.Track);
        }

        private void Ends(Transform wrap, NumberRange range)
        {
            GameObject node = _p.Node("Ends", wrap);
            KitParts.Size(node, 0f, Sizes.EndsHeight);
            KitParts.Stretch(_p.Text(node.transform, NumberText.Of(range.Min), TextStyle.SmallDim).rectTransform, 0f);
            KitParts.Stretch(_p.Text(node.transform, NumberText.Of(range.Max), TextStyle.SmallDim.Aligned(TextAlignmentOptions.Right)).rectTransform, 0f);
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
    }
}
