using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Kit
{
    // A label's size, color and alignment, named after its role in holdfast-ui-design.
    public readonly struct TextStyle
    {
        public TextStyle(float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left, bool bold = false)
        {
            Size = size;
            Color = color;
            Align = align;
            Bold = bold;
            Marked = false;
        }

        private TextStyle(TextStyle basis, bool marked)
        {
            Size = basis.Size;
            Color = basis.Color;
            Align = basis.Align;
            Bold = basis.Bold;
            Marked = marked;
        }

        public float Size { get; }
        public Color Color { get; }
        public TextAlignmentOptions Align { get; }

        // The mockup's headings, group names and primary labels are semibold; the borrowed font has bold, not semibold.
        public bool Bold { get; }

        // Read as rich text: only for strings the kit built (RichName), where a player's own words sit inside noparse.
        public bool Marked { get; }

        public static TextStyle Body => new(Sizes.Body, Palette.Ink);
        public static TextStyle BodyDim => new(Sizes.Body, Palette.Dim);
        public static TextStyle Small => new(Sizes.Small, Palette.Ink);
        public static TextStyle SmallDim => new(Sizes.Small, Palette.Dim);
        public static TextStyle Heading => new(Sizes.Heading, Palette.Ink, TextAlignmentOptions.Left, true);

        public TextStyle Colored(Color color) => new(new TextStyle(Size, color, Align, Bold), Marked);

        public TextStyle Aligned(TextAlignmentOptions align) => new(new TextStyle(Size, Color, align, Bold), Marked);

        public TextStyle Strong() => new(new TextStyle(Size, Color, Align, true), Marked);

        public TextStyle Rich() => new(this, true);
    }

    public readonly struct ButtonSpec
    {
        public ButtonSpec(string label, Action clicked, bool primary = false, string confirmKey = "")
        {
            Label = label;
            Clicked = clicked;
            Primary = primary;
            ConfirmKey = confirmKey ?? string.Empty;
        }

        public string Label { get; }
        public Action Clicked { get; }
        public bool Primary { get; }

        // Set, the button asks twice: the first press arms it for a few seconds (holdfast-ui-design).
        // The key names the action within its tab, so a rebuild while armed still shows it armed.
        public string ConfirmKey { get; }

        public bool Confirms => ConfirmKey.Length > 0;
    }

    public readonly struct NumberRange
    {
        public NumberRange(double min, double max, double hardMax, double step)
        {
            Min = min;
            Max = max;
            HardMax = hardMax;
            Step = step;
        }

        public double Min { get; }
        public double Max { get; }
        public double HardMax { get; }
        public double Step { get; }
        public bool IsWhole => Step >= 1;

        // Onto the step's grid and within the range: a step of 1 gives whole counts, and a given step is kept exactly, never rounded to tenths.
        public double Snap(double value)
        {
            double snapped = Step > 0 ? Math.Round(value / Step) * Step : value;
            return Math.Max(Min, Math.Min(HardMax, snapped));
        }

        public string Text(double value) => NumberText.Of(Snap(value), Step);
    }

    // A whole count stepped and typed within its range: Bans' rule counts, Logs' kept rounds, a group's immunity; the unit reads after it.
    public readonly struct CountSpec
    {
        public CountSpec(NumberRange range, double value, Action<double> changed, string unit = "")
        {
            Range = range;
            Value = value;
            Changed = changed;
            Unit = unit ?? string.Empty;
        }

        public NumberRange Range { get; }
        public double Value { get; }
        public Action<double> Changed { get; }
        public string Unit { get; }
    }

    // A slider with its value: where it starts, the bubble's words for a value, and what a move does.
    public readonly struct SliderSpec
    {
        public SliderSpec(NumberRange range, float start, Func<float, string> describe, Action<float> changed)
        {
            Range = range;
            Start = start;
            Describe = describe;
            Changed = changed;
        }

        public NumberRange Range { get; }
        public float Start { get; }
        public Func<float, string> Describe { get; }
        public Action<float> Changed { get; }
    }

    // A number box: its text, the hint shown while empty, what typing it commits, and a unit after it.
    public readonly struct BoxSpec
    {
        public BoxSpec(string text, string hint, Action<string> typed, string unit = "")
        {
            Text = text ?? string.Empty;
            Hint = hint ?? string.Empty;
            Typed = typed;
            Unit = unit ?? string.Empty;
        }

        public string Text { get; }
        public string Hint { get; }

        // Null makes the box read only, as an ordered choice's stepper is.
        public Action<string> Typed { get; }
        public string Unit { get; }
    }

    // Minus, a box and plus, joined: Next turns the box's text and a step of -1 or 1 into the value to show and set.
    public readonly struct StepperSpec
    {
        public StepperSpec(BoxSpec box, Func<string, int, string> next, Action<string> stepped)
        {
            Box = box;
            Next = next;
            Stepped = stepped;
        }

        public BoxSpec Box { get; }
        public Func<string, int, string> Next { get; }
        public Action<string> Stepped { get; }
    }

    public sealed class PopupRequest
    {
        public List<PanelChoice> Choices { get; set; } = new();

        // A swatch per choice value that has a color, as the arenas do; the default row ("") takes arena 1's.
        public Dictionary<string, Color> Colors { get; set; } = new();

        // A strip of a few colors per choice value, drawn in place of the single swatch: a theme's window, panels, text and accent (phase 14).
        public Dictionary<string, Color[]> Strips { get; set; } = new();
        public string Current { get; set; } = string.Empty;
        public Action<string> Picked { get; set; }

        // Runs as the list opens, as an option's help column follows the dropdown being opened.
        public Action Opened { get; set; }

        // What the face reads while nothing is picked and no choice stands for that.
        public string EmptyLabel { get; set; } = DropdownText.PickOne;

        // Zero takes the row's room; the height defaults to a control's.
        public float Width { get; set; }
        public float Height { get; set; } = Sizes.Control;
    }

    // A text field: its starting text, the hint shown while empty, and its width (0 grows).
    public readonly struct FieldSpec
    {
        public FieldSpec(string text, string hint, float width = 0f)
        {
            Text = text ?? string.Empty;
            Hint = hint ?? string.Empty;
            Width = width;
        }

        public string Text { get; }
        public string Hint { get; }
        public float Width { get; }
    }

    // One cell of a table row: its text, a fixed width or, at 0, a share of what the row has left by weight.
    public readonly struct CellSpec
    {
        public CellSpec(string text, float width, TextStyle style, float weight = 1f)
        {
            Text = text ?? string.Empty;
            Width = width;
            Style = style;
            Weight = weight;
        }

        public string Text { get; }
        public float Width { get; }
        public TextStyle Style { get; }
        public float Weight { get; }
    }

    // A form row's label: its words, the column's label width, and whether its value is staged (Gold).
    public readonly struct LabelSpec
    {
        public LabelSpec(string text, float width, bool staged = false)
        {
            Text = text ?? string.Empty;
            Width = width;
            Staged = staged;
        }

        public string Text { get; }
        public float Width { get; }
        public bool Staged { get; }
    }

    // A scrolling column: its name, its width (0 grows), whether it sits on Rail, and whether it is padded (a list column's rows run edge to edge instead).
    public readonly struct ColumnSpec
    {
        public ColumnSpec(string name, float width, bool rail = false, bool padded = true)
        {
            Name = name;
            Width = width;
            Rail = rail;
            Padded = padded;
        }

        public string Name { get; }
        public float Width { get; }
        public bool Rail { get; }
        public bool Padded { get; }
    }

    // A small picture: the game's sprite when it has one, else letters in a box or a color swatch.
    public readonly struct IconSpec
    {
        public IconSpec(Sprite sprite, string letters, Color? swatch = null)
        {
            Sprite = sprite;
            Letters = letters ?? string.Empty;
            Swatch = swatch;
        }

        public Sprite Sprite { get; }
        public string Letters { get; }
        public Color? Swatch { get; }
    }

    // The staged bar along a tab's bottom: how many changes wait, and what Apply and Revert do.
    public readonly struct ApplySpec
    {
        public ApplySpec(string waiting, int count, (Action Apply, Action Revert) actions)
        {
            Waiting = waiting ?? string.Empty;
            Count = count;
            Apply = actions.Apply;
            Revert = actions.Revert;
        }

        public string Waiting { get; }
        public int Count { get; }
        public Action Apply { get; }
        public Action Revert { get; }

        public string ApplyLabel => LabelFor(Count);

        public static string LabelFor(int staged) => staged > 0 ? $"Apply {staged}" : "Apply";

        public static string Changes(int staged) => $"{staged} change{(staged == 1 ? string.Empty : "s")}";

        // The words before Apply on a staged screen with nothing else in its bar.
        public static string WaitingFor(int staged) => staged == 0 ? "No changes. Changes wait here until Apply." : $"{Changes(staged)} waiting";
    }
}
