using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Client;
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
        private const string WhereIStand = "Where I stand";
        private const string TypeIt = "Type it";
        private const string AxisX = "x";
        private const string AxisZ = "z";
        private const int PointParts = 2;

        private readonly Widgets _w;
        private readonly Popup _popup;
        private readonly PanelPresenter _presenter;
        private readonly ArenaControls _arenas;

        public OptionControls(Widgets widgets, Popup popup, PanelPresenter presenter)
        {
            _w = widgets;
            _popup = popup;
            _presenter = presenter;
            _arenas = new ArenaControls(widgets, popup, presenter);
            Players = new PlayerFinder(widgets, popup, presenter);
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
            if (ctx.Option.Max == null) NumberBox(ctx, range);
            else if (ctx.Option.Typed) SliderWithBox(ctx, range);
            else if (range.IsWhole && range.Max - range.Min <= SmallCountSpan) Stepper(ctx, NumberBox(ctx, range), (now, step) => range.Text(Parse(now, Parse(ctx.Option.SettingValue, range.Min)) + step * range.Step));
            else SliderFor(ctx, range);
        }

        private TMP_InputField NumberBox(OptionContext ctx, NumberRange range)
        {
            string hint = ctx.Option.SettingValue.Length > 0 ? ctx.Option.SettingValue : ctx.Option.DefaultLabel;
            TMP_InputField box = CenteredBox(ctx, hint, text => _presenter.SetValue(ctx.Entry, ctx.Option, Typed(text, ctx.Option, range)));
            box.contentType = TMP_InputField.ContentType.DecimalNumber;
            return box;
        }

        private TMP_InputField CenteredBox(OptionContext ctx, string hint, Action<string> changed)
        {
            TMP_InputField box = _w.Field(ctx.Control, hint, changed);
            box.SetTextWithoutNotify(_presenter.ValueOf(ctx.Entry, ctx.Option));
            Widgets.Size(box.gameObject, Sizes.NumberBox, Sizes.Control).flexibleWidth = 0f;
            box.textComponent.alignment = TextAlignmentOptions.Center;
            ((TextMeshProUGUI)box.placeholder).alignment = TextAlignmentOptions.Center;
            return box;
        }

        // An ordered set, such as fight sizes, stepped one choice at a time; left alone the box shows the setting's value as its hint.
        private void ChoiceStepper(OptionContext ctx)
        {
            List<PanelChoice> choices = ctx.Option.Values;
            string hint = ctx.Option.SettingValue.Length > 0 ? ctx.Option.SettingValue : ctx.Option.DefaultLabel;
            TMP_InputField box = CenteredBox(ctx, hint, _ => { });
            box.readOnly = true;
            string Next(string now, int step)
            {
                int at = Math.Max(0, choices.FindIndex(c => c.Value == (now.Length > 0 ? now : hint)));
                return choices[Math.Max(0, Math.Min(choices.Count - 1, at + step))].Value;
            }
            Stepper(ctx, box, Next);
        }

        // next takes the box's text and a step of -1 or 1, and gives the value to show.
        private void Stepper(OptionContext ctx, TMP_InputField box, Func<string, int, string> next)
        {
            void Nudge(int direction)
            {
                string value = next(box.text, direction);
                box.SetTextWithoutNotify(value);
                _presenter.SetValue(ctx.Entry, ctx.Option, value);
            }

            Button minus = _w.Step(ctx.Control, "-", () => Nudge(-1));
            minus.transform.SetSiblingIndex(box.transform.GetSiblingIndex());
            _w.Step(ctx.Control, "+", () => Nudge(1));
        }

        private void SliderWithBox(OptionContext ctx, NumberRange range)
        {
            float start = (float)Parse(_presenter.ValueOf(ctx.Entry, ctx.Option), Parse(ctx.Option.SettingValue, range.Min));
            TMP_InputField box = null;
            Slider slider = _w.PlainSlider(ctx.Control, new SliderSpec(range, start, null, slid =>
            {
                box?.SetTextWithoutNotify(range.Text(slid));
                _presenter.SetValue(ctx.Entry, ctx.Option, range.Text(slid));
            }));
            string hint = ctx.Option.SettingValue.Length > 0 ? ctx.Option.SettingValue : ctx.Option.DefaultLabel;
            box = CenteredBox(ctx, hint, text =>
            {
                string value = Typed(text, ctx.Option, range);
                _presenter.SetValue(ctx.Entry, ctx.Option, value);
                if (value.Length > 0) slider.SetValueWithoutNotify((float)Parse(value, range.Min));
            });
            box.contentType = TMP_InputField.ContentType.DecimalNumber;
        }

        // Left alone, the bubble names the value the rc would use anyway: "12 default".
        private void SliderFor(OptionContext ctx, NumberRange range)
        {
            string fallback = range.Text(Parse(ctx.Option.SettingValue, range.Min));
            string untouched = ctx.Option.SettingValue.Length == 0 && ctx.Option.DefaultLabel.Length > 0 ? $"{ctx.Option.DefaultLabel} default" : $"{fallback} default";
            string Describe(float value) => _presenter.ValueOf(ctx.Entry, ctx.Option).Length > 0 ? range.Text(value) : untouched;
            float start = (float)Parse(_presenter.ValueOf(ctx.Entry, ctx.Option), Parse(fallback, range.Min));
            _w.ValueSlider(ctx.Control, new SliderSpec(range, start, Describe, value => _presenter.SetValue(ctx.Entry, ctx.Option, range.Text(value))));
        }

        private void Flag(OptionContext ctx)
        {
            bool on = _presenter.ValueOf(ctx.Entry, ctx.Option) == CommandText.On;
            _w.Switch(ctx.Control, on, state => _presenter.SetValue(ctx.Entry, ctx.Option, state ? CommandText.On : string.Empty));
        }

        private void Choice(OptionContext ctx)
        {
            var request = new PopupRequest { Choices = ChoicesOf(ctx), Colors = ColorsOf(ctx.Page, ctx.Option) };
            GameObject face = _w.Node("Dropdown", ctx.Control);
            Widgets.Size(face, 0f, Sizes.Control).flexibleWidth = 1f;
            ChoiceFace shown = _w.DropdownFace(face, () =>
            {
                request.Current = _presenter.ValueOf(ctx.Entry, ctx.Option);
                _presenter.Focus(ctx.Option);
                _popup.Open((RectTransform)face.transform, request);
            });
            request.Picked = picked =>
            {
                _presenter.SetValue(ctx.Entry, ctx.Option, picked);
                ShowChoice(shown, request, picked);
            };
            ShowChoice(shown, request, _presenter.ValueOf(ctx.Entry, ctx.Option));
        }

        // The setting's default reads Dim, so a chosen value stands out from the one the rc would use anyway.
        private static void ShowChoice(ChoiceFace face, PopupRequest request, string value)
        {
            Color? swatch = request.Colors.TryGetValue(value, out Color color) ? color : null;
            face.Show(LabelOf(request.Choices, value), value.Length == 0, swatch);
        }

        // Arena 1's color stands for the default row, since an arena left empty means arena 1.
        private static Dictionary<string, Color> ColorsOf(PanelPage page, PanelOption option)
        {
            var colors = new Dictionary<string, Color>();
            if (option.Type != OptionTypes.Arena) return colors;

            foreach (KeyValuePair<int, Color> arena in ArenaControls.ColorsOf(page))
            {
                colors[Invariant(arena.Key)] = arena.Value;
                if (arena.Key == 1) colors[string.Empty] = arena.Value;
            }
            return colors;
        }

        // A point is typed as x and z; with HereValue a button sends where the player stands instead, and the control then says so with a way back to typing.
        private void Point(OptionContext ctx)
        {
            Widgets.Clear(ctx.Control);
            string value = _presenter.ValueOf(ctx.Entry, ctx.Option);
            bool canStand = ctx.Option.HereValue.Length > 0;
            if (canStand && value == ctx.Option.HereValue) Standing(ctx);
            else Typed(ctx, value, canStand);
        }

        private void Standing(OptionContext ctx)
        {
            GameObject here = _w.Node("Here", ctx.Control);
            _w.Box(here, Palette.AccentFill, Color.clear);
            Widgets.Size(here, 0f, Sizes.Control).flexibleWidth = 1f;
            Widgets.Inset(_w.Text(here.transform, WhereIStand, TextStyle.Body).rectTransform, Sizes.FaceInset);
            _w.Press(ctx.Control, new ButtonSpec(TypeIt, () => Repoint(ctx, string.Empty)));
        }

        // Both boxes are needed: with either left empty the option sends nothing, as an rc without the point would.
        private void Typed(OptionContext ctx, string value, bool canStand)
        {
            string[] parts = value.Trim('(', ')').Split(',');
            bool hasPoint = parts.Length == PointParts;
            TMP_InputField xBox = null, zBox = null;
            void Commit(string _) => _presenter.SetValue(ctx.Entry, ctx.Option, xBox.text.Length > 0 && zBox.text.Length > 0 ? $"({xBox.text},{zBox.text})" : string.Empty);
            xBox = _w.Field(ctx.Control, AxisX, Commit);
            zBox = _w.Field(ctx.Control, AxisZ, Commit);
            xBox.SetTextWithoutNotify(hasPoint ? parts[0] : string.Empty);
            zBox.SetTextWithoutNotify(hasPoint ? parts[1] : string.Empty);
            if (canStand) _w.Press(ctx.Control, new ButtonSpec(WhereIStand, () => Repoint(ctx, ctx.Option.HereValue)));
        }

        private void Repoint(OptionContext ctx, string value)
        {
            _presenter.SetValue(ctx.Entry, ctx.Option, value);
            Point(ctx);
        }

        private void Text(OptionContext ctx)
        {
            TMP_InputField field = _w.Field(ctx.Control, ctx.Option.Placeholder, text => _presenter.SetValue(ctx.Entry, ctx.Option, text));
            field.SetTextWithoutNotify(_presenter.ValueOf(ctx.Entry, ctx.Option));
        }

        // A choice whose When rule fails is left out of the list, as the option's own rule leaves out a whole row.
        private List<PanelChoice> ChoicesOf(OptionContext ctx)
        {
            var choices = new List<PanelChoice>();
            PanelChoice fallback = FallbackOf(ctx.Option);
            if (fallback != null) choices.Add(fallback);

            if (ctx.Option.Type == OptionTypes.Arena) ctx.Page.Arenas.ForEach(a => choices.Add(new PanelChoice { Value = Invariant(a.Number), Label = $"Arena {a.Number}" }));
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

        private static string Clamp(string text, NumberRange range)
        {
            if (text.Trim().Length == 0) return string.Empty;
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? range.Text(value) : string.Empty;
        }

        private static double Parse(string text, double fallback) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : fallback;

        private static string Invariant(int number) => number.ToString(CultureInfo.InvariantCulture);
    }
}
