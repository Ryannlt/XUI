using System;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    // The colors a theme sets; Gold, Ok and Refused stay fixed in every theme (holdfast-ui-design).
    public sealed class Theme
    {
        public Color Ink { get; set; }
        public Color Dim { get; set; }
        public Color Faint { get; set; }
        public Color Accent { get; set; }
        public Color Window { get; set; }
        public Color Rail { get; set; }
        public Color Raised { get; set; }
        public Color Line { get; set; }

        public Theme Copy() => (Theme)MemberwiseClone();
    }

    // The heights and spacing a density sets; widths stay the same in every density.
    public sealed class Density
    {
        public float Row { get; set; }
        public float Control { get; set; }
        public float PillRow { get; set; }
        public float Bar { get; set; }
        public float Segment { get; set; }
        public float Gap { get; set; }
        public float Group { get; set; }
        public float Pad { get; set; }
    }

    public readonly struct TextSizes
    {
        public TextSizes(float small, float body, float heading)
        {
            Small = small;
            Body = body;
            Heading = heading;
        }

        public float Small { get; }
        public float Body { get; }
        public float Heading { get; }
    }

    // What one player's panel looks like: colors, heights, text sizes, the two faces and where the window opens.
    public sealed class LookValues
    {
        public Theme Theme { get; set; }
        public Density Density { get; set; }
        public TextSizes Text { get; set; }
        public string TextFace { get; set; } = string.Empty;
        public string HeadingFace { get; set; } = string.Empty;

        // One of the nine screen spots in reading order; -1 keeps wherever the player last dragged the window.
        public int Spot { get; set; } = -1;
    }

    // The tokens every view reads through Palette and Sizes, swapped whole when the player changes their look.
    // Static because ~280 call sites read the tokens as statics; PanelWindow resets it on unload.
    public static class Look
    {
        // The house tokens from the holdfast-ui-design skill (tokens.md).
        public static readonly Theme Holdfast = new()
        {
            Ink = Hex("#f2ecef"), Dim = Hex("#9a8f96"), Faint = Hex("#6b626a"), Accent = Hex("#ff3c3c"),
            Window = Hex("#1c171b"), Rail = Hex("#120e11"), Raised = Hex("#262027"), Line = Hex("#3a3038"),
        };

        public static readonly Density Normal = new() { Row = 32f, Control = 40f, PillRow = 38f, Bar = 54f, Segment = 34f, Gap = 6f, Group = 16f, Pad = 16f };
        public static readonly Density Compact = new() { Row = 28f, Control = 34f, PillRow = 32f, Bar = 46f, Segment = 30f, Gap = 4f, Group = 12f, Pad = 12f };
        public static readonly TextSizes NormalText = new(16f, 18f, 22f);
        public static readonly TextSizes LargeText = new(18f, 20f, 24f);

        public static event Action Changed;

        public static LookValues Current { get; private set; } = Default();

        public static LookValues Default() => new() { Theme = Holdfast.Copy(), Density = Normal, Text = NormalText };

        public static void Use(LookValues look)
        {
            Current = look ?? Default();
            Changed?.Invoke();
        }

        private static Color Hex(string hex) => RichName.TryParseHex(hex, out Color color) ? color : Color.magenta;

        public static void Reset()
        {
            Current = Default();
            Changed = null;
        }
    }
}
