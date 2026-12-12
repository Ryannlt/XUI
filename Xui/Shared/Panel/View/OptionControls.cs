using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // One control per option type, as holdfast-ui-design's table lists them (Strategy, picked by the option's type).
    // No control owns its value: each reads it from the presenter and writes back through it.
    public sealed class OptionControls
    {
        // Ryan: a whole-number count whose common range spans 20 or less gets a stepper (2026-11-17), anything else a slider with its value (2026-11-18).
        private const double SmallCountSpan = 20;

        // holdfast-ui-design: tenths at most, one decimal only when the range is 10 or less.
        private const double DecimalSpan = 10;
        private const double Tenth = 0.1;
        private const double Whole = 1;
        private const string SetToMyLocation = "Set to My Location";
        private const string MyLocation = "My location";
        private const string TypeIt = "Type it";
        private const string AxisX = "x";
        private const string AxisZ = "z";
        private const float AxisWidth = 90f;
        private const int PointParts = 2;

        private readonly UiKit _kit;
        private readonly PanelPresenter _presenter;
        private readonly ArenaControls _arenas;

        public OptionControls(UiKit kit, PanelPresenter presenter)
        {
            _kit = kit;
            _presenter = presenter;
            _arenas = new ArenaControls(kit, presenter);
            Players = new PlayerFinder(kit, presenter);
        }

        public PlayerFinder Players { get; }

        public void Build(OptionContext ctx)
        {
            switch (ctx.Option.Type)
            {
                case OptionTypes.Number: Number(ctx); break;
                case OptionTypes.Flag: Flag(ctx); break;
                case OptionTypes.Arenas: _arenas.Build(ctx); break;
                case OptionTypes.Point: Point(ctx); break;
                case OptionTypes.Set when ctx.Option.Stepper: ChoiceStepper(ctx); break;
                case OptionTypes.Set when ctx.Option.Segments: SegmentChoice(ctx); break;
                case OptionTypes.Color: ColorOption(ctx); break;
                case OptionTypes.Set:
                case OptionTypes.Arena: Choice(ctx); break;
                case OptionTypes.Player: Players.Option(ctx); break;
                case OptionTypes.Name when !ctx.Option.Free: Choice(ctx); break;
                default: Text(ctx); break;
            }
        }

        // A number with no max is typed, for values a slider can't cover such as coordinates, ids and ports.
        private void Number(OptionContext ctx)
        {
            NumberRange range = RangeOf(ctx.Option);
            if (ctx.Option.Clock) ClockSlider(ctx, range);
            else if (ctx.Option.Max == null) _kit.Fields.Number(ctx.Control, NumberBox(ctx, range), Corners.All);
            else if (ctx.Option.Typed) SliderWithBox(ctx, range);
            else if (range.IsWhole && range.Max - range.Min <= SmallCountSpan) CountStepper(ctx, range);
            else SliderFor(ctx, range);
        }

        private BoxSpec NumberBox(OptionContext ctx, NumberRange range) =>
            new(_presenter.ValueOf(ctx.Entry, ctx.Option), HintOf(ctx.Option), text => _presenter.SetValue(ctx.Entry, ctx.Option, Typed(text, ctx.Option, range)));

        private void CountStepper(OptionContext ctx, NumberRange range)
        {
            string Next(string now, int step) => range.Text(Parse(now, Parse(ctx.Option.SettingValue, range.Min)) + step * range.Step);
            _kit.Numbers.Stepper(ctx.Control, new StepperSpec(NumberBox(ctx, range), Next, value => _presenter.SetValue(ctx.Entry, ctx.Option, value)));
        }

        // An ordered set, such as fight sizes, stepped one choice at a time; left alone the box shows the setting's value as its hint.
        private void ChoiceStepper(OptionContext ctx)
        {
            List<PanelChoice> choices = ctx.Option.Values;
            string hint = HintOf(ctx.Option);
            string Next(string now, int step)
            {
                int at = Math.Max(0, choices.FindIndex(c => c.Value == (now.Length > 0 ? now : hint)));
                return choices[Math.Max(0, Math.Min(choices.Count - 1, at + step))].Value;
            }
            var box = new BoxSpec(_presenter.ValueOf(ctx.Entry, ctx.Option), hint, null);
            _kit.Numbers.Stepper(ctx.Control, new StepperSpec(box, Next, value => _presenter.SetValue(ctx.Entry, ctx.Option, value)));
        }

        // Segments show which choice is on, so a pick draws the entry again, where a dropdown face updates itself.
        private void SegmentChoice(OptionContext ctx)
        {
            string now = _presenter.ValueOf(ctx.Entry, ctx.Option);
            List<PanelChoice> shown = ctx.Option.Values.FindAll(c => _presenter.Shows(ctx.Entry, c));
            void Pick(string value)
            {
                _presenter.SetValue(ctx.Entry, ctx.Option, value);
                _presenter.Refresh();
            }
            _kit.Choices.Segments(ctx.Control, shown.ConvertAll(c => new ButtonSpec(c.Label.Length > 0 ? c.Label : c.Value, () => Pick(c.Value), string.Equals(c.Value, now, StringComparison.OrdinalIgnoreCase))));
        }

        // Was is the color the option started from, so the player sees what Revert gives back; a wall color has no readability fence.
        private void ColorOption(OptionContext ctx)
        {
            Color was = RgbText.TryRead(ctx.Option.SettingValue, out Color start) ? start : Palette.Accent;
            Color now = RgbText.TryRead(_presenter.ValueOf(ctx.Entry, ctx.Option), out Color typed) ? typed : was;
            void Changed(Hsv hsv) => _presenter.SetValue(ctx.Entry, ctx.Option, RgbText.Of(ColorMath.FromHsv(hsv)));
            KitParts.Size(ctx.Control.gameObject, 0f, Pickers.ColorHeight);
            _kit.Pickers.Color(ctx.Control, new ColorSpec(ColorMath.ToHsv(now), was, (Changed, _ => true)));
        }

        // The slider and the box both read m:ss; the value sent is seconds, and a typed time draws the slider again at its place.
        private void ClockSlider(OptionContext ctx, NumberRange range)
        {
            double seconds = Parse(_presenter.ValueOf(ctx.Entry, ctx.Option), Parse(ctx.Option.SettingValue, range.Min));
            void Typed(string text)
            {
                if (!ClockText.TryRead(text, out double typed)) return;
                _presenter.SetValue(ctx.Entry, ctx.Option, range.Text(typed));
                _presenter.Refresh();
            }
            var slider = new SliderSpec(range, (float)seconds, value => ClockText.Of(value), slid => _presenter.SetValue(ctx.Entry, ctx.Option, range.Text(slid)));
            _kit.Numbers.Boxed(ctx.Control, slider, new BoxSpec(ClockText.Of(seconds), string.Empty, Typed));
        }

        private void SliderWithBox(OptionContext ctx, NumberRange range)
        {
            float start = (float)Parse(_presenter.ValueOf(ctx.Entry, ctx.Option), Parse(ctx.Option.SettingValue, range.Min));
            var slider = new SliderSpec(range, start, null, slid => _presenter.SetValue(ctx.Entry, ctx.Option, range.Text(slid)));
            _kit.Numbers.Boxed(ctx.Control, slider, NumberBox(ctx, range));
        }

        // Left alone, the bubble names the value the rc would use anyway: "12 default".
        private void SliderFor(OptionContext ctx, NumberRange range)
        {
            string fallback = range.Text(Parse(ctx.Option.SettingValue, range.Min));
            string untouched = ctx.Option.SettingValue.Length == 0 && ctx.Option.DefaultLabel.Length > 0 ? $"{ctx.Option.DefaultLabel} default" : $"{fallback} default";
            string Describe(float value) => _presenter.ValueOf(ctx.Entry, ctx.Option).Length > 0 ? range.Text(value) : untouched;
            float start = (float)Parse(_presenter.ValueOf(ctx.Entry, ctx.Option), Parse(fallback, range.Min));
            _kit.Numbers.Valued(ctx.Control, new SliderSpec(range, start, Describe, value => _presenter.SetValue(ctx.Entry, ctx.Option, range.Text(value))));
        }

        private void Flag(OptionContext ctx)
        {
            bool on = _presenter.ValueOf(ctx.Entry, ctx.Option) == CommandText.On;
            _kit.Choices.Switch(ctx.Control, on, state => _presenter.SetValue(ctx.Entry, ctx.Option, state ? CommandText.On : string.Empty));
        }

        private void Choice(OptionContext ctx)
        {
            var request = new PopupRequest
            {
                Choices = ChoicesOf(ctx), Colors = ColorsOf(ctx.Page, ctx.Option), Current = _presenter.ValueOf(ctx.Entry, ctx.Option),
                Picked = picked => _presenter.SetValue(ctx.Entry, ctx.Option, picked), Opened = () => _presenter.Focus(ctx.Option),
            };
            _kit.Choices.Dropdown(ctx.Control, request);
        }

        // Arena 1's color stands for the default row, since an arena left empty means arena 1.
        private static Dictionary<string, Color> ColorsOf(PanelPage page, PanelOption option)
        {
            var colors = new Dictionary<string, Color>();
            if (option.Type != OptionTypes.Arena) return colors;

            foreach (KeyValuePair<int, Color> arena in ArenaControls.ColorsOf(page))
            {
                colors[NumberText.Of(arena.Key)] = arena.Value;
                if (arena.Key == 1) colors[string.Empty] = arena.Value;
            }
            return colors;
        }

        // A point is typed as x and z; with HereValue a button sends where the player stands instead, and the control then says so with a way back to typing.
        private void Point(OptionContext ctx)
        {
            KitParts.Clear(ctx.Control);
            string value = _presenter.ValueOf(ctx.Entry, ctx.Option);
            if (ctx.Option.HereValue.Length == 0)
            {
                TypedPoint(ctx, ctx.Control, value);
                return;
            }

            (Transform where, Transform toggle) = PointLines(ctx.Control);
            bool standing = value == ctx.Option.HereValue;
            if (standing) Standing(where);
            else TypedPoint(ctx, where, value);
            string next = standing ? string.Empty : ctx.Option.HereValue;
            _kit.Buttons.Press(toggle, new ButtonSpec(standing ? TypeIt : SetToMyLocation, () => Repoint(ctx, next)));
        }

        // Two boxes and the button overflowed the option column in game (Ryan, 2026-12-11), so the button takes a line under the location.
        private (Transform Where, Transform Toggle) PointLines(Transform control)
        {
            float twoLines = Sizes.Control + Sizes.Gap + Sizes.Control;
            KitParts.Size(control.gameObject, 0f, twoLines);
            GameObject lines = _kit.Parts.Node("Lines", control);
            _kit.Parts.Column(lines, Sizes.Gap);
            KitParts.Grow(lines, twoLines);
            return (PointLine(lines, "Where"), PointLine(lines, "Toggle"));
        }

        private Transform PointLine(GameObject lines, string name)
        {
            GameObject line = _kit.Parts.Node(name, lines.transform);
            _kit.Parts.Row(line, Sizes.Gap);
            KitParts.Grow(line, Sizes.Control);
            return line.transform;
        }

        private void Standing(Transform line)
        {
            GameObject here = _kit.Parts.Node("Here", line);
            _kit.Parts.Box(here, Palette.AccentFill, Color.clear);
            KitParts.Grow(here, Sizes.Control);
            KitParts.Inset(_kit.Parts.Text(here.transform, MyLocation, TextStyle.Body).rectTransform, Sizes.FaceInset);
        }

        // Both boxes are needed: with either left empty the option sends nothing, as an rc without the point would.
        private void TypedPoint(OptionContext ctx, Transform line, string value)
        {
            string[] parts = value.Trim('(', ')').Split(',');
            bool hasPoint = parts.Length == PointParts;
            TMPro.TMP_InputField xBox = null, zBox = null;
            void Commit(string _) => _presenter.SetValue(ctx.Entry, ctx.Option, xBox.text.Length > 0 && zBox.text.Length > 0 ? $"({xBox.text},{zBox.text})" : string.Empty);
            xBox = _kit.Fields.Text(line, new FieldSpec(hasPoint ? parts[0] : string.Empty, AxisX, AxisWidth), Commit);
            zBox = _kit.Fields.Text(line, new FieldSpec(hasPoint ? parts[1] : string.Empty, AxisZ, AxisWidth), Commit);
        }

        private void Repoint(OptionContext ctx, string value)
        {
            _presenter.SetValue(ctx.Entry, ctx.Option, value);
            Point(ctx);
        }

        private void Text(OptionContext ctx) =>
            _kit.Fields.Text(ctx.Control, new FieldSpec(_presenter.ValueOf(ctx.Entry, ctx.Option), ctx.Option.Placeholder), text => _presenter.SetValue(ctx.Entry, ctx.Option, text));

        // A choice whose When rule fails is left out of the list, as the option's own rule leaves out a whole row.
        private List<PanelChoice> ChoicesOf(OptionContext ctx)
        {
            var choices = new List<PanelChoice>();
            PanelChoice fallback = FallbackOf(ctx.Option);
            if (fallback != null) choices.Add(fallback);

            if (ctx.Option.Type == OptionTypes.Arena) ctx.Page.Arenas.ForEach(a => choices.Add(new PanelChoice { Value = NumberText.Of(a.Number), Label = $"Arena {a.Number}" }));
            else choices.AddRange(ctx.Option.Values.FindAll(c => _presenter.Shows(ctx.Entry, c)));
            return choices;
        }

        // An option left empty uses its setting, exactly as the rc does, and the first row says so (holdfast-ui-design).
        private static PanelChoice FallbackOf(PanelOption option)
        {
            if (option.Type == OptionTypes.Arena) return new PanelChoice { Label = "Default: arena 1" };
            if (option.SettingValue.Length > 0) return new PanelChoice { Label = $"Default: {LabelOf(option.Values, option.SettingValue)}" };
            if (option.DefaultLabel.Length > 0) return new PanelChoice { Label = $"Default: {option.DefaultLabel}" };
            return option.Optional ? new PanelChoice { Label = "None" } : null;
        }

        private static string LabelOf(List<PanelChoice> choices, string value)
        {
            PanelChoice match = choices.Find(c => string.Equals(c.Value, value, StringComparison.OrdinalIgnoreCase));
            return match != null ? match.Label : value;
        }

        private static string HintOf(PanelOption option) => option.SettingValue.Length > 0 ? option.SettingValue : option.DefaultLabel;

        private static NumberRange RangeOf(PanelOption option)
        {
            double min = option.Min ?? 0, max = option.Max ?? min + Whole;
            double step = option.Step is > 0 ? option.Step.Value : max - min <= DecimalSpan ? Tenth : Whole;
            return new NumberRange(min, max, option.HardMax ?? max, step);
        }

        // An emptied box falls back to the option's default, so a positional number never drops out and shifts the next one into its place.
        private static string Typed(string text, PanelOption option, NumberRange range)
        {
            string value = Clamp(text, range);
            return value.Length == 0 ? option.Value : value;
        }

        private static string Clamp(string text, NumberRange range) => NumberText.TryRead(text, out double value) ? range.Text(value) : string.Empty;

        private static double Parse(string text, double fallback) => NumberText.TryRead(text, out double value) ? value : fallback;
    }
}
