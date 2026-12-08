using System;
using System.Collections.Generic;
using Holdfast.Modding;
using TMPro;
using UnityEngine;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // A label's size, color and alignment, named after its role in holdfast-ui-design.
    public readonly struct TextStyle
    {
        public TextStyle(float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool bold = false)
        {
            Size = size;
            Color = color;
            Align = align;
            Bold = bold;
        }

        public float Size { get; }
        public Color Color { get; }
        public TextAlignmentOptions Align { get; }

        // The mockup's headings, group names and primary labels are semibold; the borrowed font has bold, not semibold.
        public bool Bold { get; }

        public static TextStyle Body => new(Sizes.Body, Palette.Ink);
        public static TextStyle BodyDim => new(Sizes.Body, Palette.Dim);
        public static TextStyle Small => new(Sizes.Small, Palette.Ink);
        public static TextStyle SmallDim => new(Sizes.Small, Palette.Dim);
        public static TextStyle Heading => new(Sizes.Heading, Palette.Ink, TextAlignmentOptions.MidlineLeft, true);

        public TextStyle Colored(Color color) => new(Size, color, Align, Bold);

        public TextStyle Aligned(TextAlignmentOptions align) => new(Size, Color, align, Bold);

        public TextStyle Strong() => new(Size, Color, Align, true);
    }

    public readonly struct ButtonSpec
    {
        public ButtonSpec(string label, Action clicked, bool primary = false, bool confirm = false)
        {
            Label = label;
            Clicked = clicked;
            Primary = primary;
            Confirm = confirm;
        }

        public string Label { get; }
        public Action Clicked { get; }
        public bool Primary { get; }

        // Asks twice: the first press arms the button for a few seconds (holdfast-ui-design).
        public bool Confirm { get; }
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

    // Where an option's control goes, and what it belongs to.
    public readonly struct OptionContext
    {
        public OptionContext(Transform control, PanelPage page, PanelEntry entry, PanelOption option)
        {
            Control = control;
            Page = page;
            Entry = entry;
            Option = option;
        }

        public Transform Control { get; }
        public PanelPage Page { get; }
        public PanelEntry Entry { get; }
        public PanelOption Option { get; }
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

    public sealed class PopupRequest
    {
        public List<PanelChoice> Choices { get; set; } = new();

        // A swatch per choice value that has a color, as the arenas do; the default row ("") takes arena 1's.
        public Dictionary<string, Color> Colors { get; set; } = new();
        public string Current { get; set; } = string.Empty;
        public Action<string> Picked { get; set; }
    }

    // What the window needs from its owner beyond the presenter: the local console, for the focus switch and the quiet unlock rc.
    public interface IPanelHost
    {
        // Null where there is no game, as in the Unity preview; the pad then stays off.
        IClientModQueries Queries { get; }

        void RunConsole(string command);

        void Unlock();
    }
}
