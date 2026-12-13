using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Appearance.Client
{
    public sealed class LookOption
    {
        public LookOption(string key, string label, string description)
        {
            Key = key;
            Label = label;
            Description = description;
        }

        public string Key { get; }
        public string Label { get; }
        public string Description { get; }
    }

    public sealed class ThemePreset
    {
        public ThemePreset(LookOption option, Theme theme, string accent)
        {
            Option = option;
            Theme = theme;
            Accent = accent;
        }

        public LookOption Option { get; }
        public Theme Theme { get; }
        public string Accent { get; }
    }

    // Every preset keeps 4.5:1 for text and Accent on Window and Raised, and every accent leads at least one theme.
    // Slate, Field, Midnight and Ember have a darker Raised, so the Refused red passes on them too.
    public static class LookPresets
    {
        public const string DefaultTheme = "holdfast";
        public const string Custom = "custom";
        public const string DefaultAccent = "red";
        public const string Normal = "normal";
        public const string LargeText = "large";
        public const string LargestText = "largest";
        public const string MediumWeight = "medium";
        public const string HeavyWeight = "heavy";
        public const string BrightGray = "bright";

        // A bold label adds 0.19 of its own, so Heavy stays under it.
        private const float MediumDilate = 0.08f;
        private const float HeavyDilate = 0.16f;
        private const float LargestGrowth = 4f;
        private const float DimToInk = 0.45f;
        private const float FaintToDim = 0.6f;

        // The first of each is the default.
        public static readonly IReadOnlyList<LookOption> TextSizes = new List<LookOption> { Plain(Normal, "Normal"), Plain(LargeText, "Large"), Plain(LargestText, "Largest") };
        public static readonly IReadOnlyList<LookOption> Weights = new List<LookOption> { Plain(Normal, "Normal"), Plain(MediumWeight, "Medium"), Plain(HeavyWeight, "Heavy") };
        public static readonly IReadOnlyList<LookOption> Grays = new List<LookOption> { Plain(Normal, "Normal"), Plain(BrightGray, "Bright") };

        // A preset's colors are written Ink, Dim, Faint, Window, Rail, Raised, Line.
        private static readonly Action<Theme, Color>[] PresetOrder =
        {
            (t, c) => t.Ink = c, (t, c) => t.Dim = c, (t, c) => t.Faint = c, (t, c) => t.Window = c, (t, c) => t.Rail = c, (t, c) => t.Raised = c, (t, c) => t.Line = c,
        };

        public static readonly IReadOnlyList<(LookOption Option, Color Color)> Accents = new List<(LookOption, Color)>
        {
            (new LookOption(DefaultAccent, "Red", string.Empty), Look.Holdfast.Accent),
            (new LookOption("blue", "Blue", string.Empty), Hex("#4a9dff")),
            (new LookOption("teal", "Teal", string.Empty), Hex("#2ec4b6")),
            (new LookOption("violet", "Violet", string.Empty), Hex("#b38aff")),
            (new LookOption("rose", "Rose", string.Empty), Hex("#ff5c9a")),
        };

        public static readonly IReadOnlyList<ThemePreset> Themes = new List<ThemePreset>
        {
            new(new LookOption(DefaultTheme, "Holdfast", "Dark plum with a red accent."), Look.Holdfast, DefaultAccent),
            Preset(new LookOption("slate", "Slate", "Blue-gray with a blue accent."), "#eef1f4 #98a2ae #5f6873 #14171c #0c0e12 #1d2128 #343c47", "blue"),
            Preset(new LookOption("field", "Field", "Dark olive with a red accent."), "#efeee4 #a19e88 #6a6853 #171812 #0e0f0a #202219 #3a3c2f", DefaultAccent),
            Preset(new LookOption("contrast", "High contrast", "Black with brighter gray text and lines."), "#ffffff #c8c8c8 #8a8a8a #050505 #000000 #1a1a1a #6a6a6a", DefaultAccent),
            Preset(new LookOption("midnight", "Midnight", "Navy with a blue accent."), "#eaeef8 #959fb8 #5b6480 #11151f #0a0d16 #1b2134 #2f3852", "blue"),
            Preset(new LookOption("ember", "Ember", "Dark brown with a red accent."), "#f4ece6 #a9978d #6f625a #1a1411 #110d0a #29201b #40342d", DefaultAccent),
            Preset(new LookOption("harbor", "Harbor", "Dark blue-green with a teal accent."), "#eaf3f2 #93a8a6 #5c6d6b #10181a #0a1012 #192426 #2c3b3d", "teal"),
            Preset(new LookOption("royal", "Royal", "Dark purple with a violet accent."), "#f0ecf6 #a299b3 #675f78 #15121d #0d0b13 #211c2c #352e45", "violet"),
            Preset(new LookOption("rosewood", "Rosewood", "Dark wine red with a rose accent."), "#f6ecef #ab959c #705c63 #1c1215 #120b0d #2a1c20 #422f35", "rose"),
            Preset(new LookOption("pine", "Pine", "Dark green with a blue accent."), "#ecf5ef #93aa9b #5a6e61 #0e1812 #08100b #16241b #2a3f31", "blue"),
        };

        public static readonly LookOption CustomOption = new(Custom, "Custom", "Your own colors, starting from the theme you had.");

        public static bool IsTheme(string key) => key == Custom || PresetOf(key) != null;

        public static bool IsAccent(string key) => Has(Accents, a => a.Option.Key == key);

        // The key itself when the list has it, the default otherwise.
        public static string Known(IReadOnlyList<LookOption> options, string key) => Has(options, o => o.Key == key) ? key : options[0].Key;

        private static bool Has<T>(IReadOnlyList<T> list, Predicate<T> wanted)
        {
            foreach (T item in list)
            {
                if (wanted(item)) return true;
            }
            return false;
        }

        public static ThemePreset PresetOf(string key)
        {
            foreach (ThemePreset preset in Themes)
            {
                if (preset.Option.Key == key) return preset;
            }
            return null;
        }

        public static Color AccentOf(string key)
        {
            foreach ((LookOption option, Color color) in Accents)
            {
                if (option.Key == key) return color;
            }
            return Look.Holdfast.Accent;
        }

        public static Theme ThemeOf(LookChoice choice)
        {
            if (choice.IsCustom) return choice.Custom.Copy();
            Theme theme = (PresetOf(choice.Theme) ?? Themes[0]).Theme.Copy();
            theme.Accent = AccentOf(choice.Accent);
            return theme;
        }

        public static LookValues Build(LookChoice choice) => new()
        {
            Theme = choice.Gray == BrightGray ? Brighter(ThemeOf(choice)) : ThemeOf(choice),
            Density = DensityOf(choice),
            Text = SizesOf(choice.Text),
            Dilate = DilateOf(choice.Weight),
            TextFace = choice.Font,
            HeadingFace = choice.Heading,
            Spot = choice.Spot,
            KeyHint = choice.KeyHint,
        };

        private static Density DensityOf(LookChoice choice)
        {
            Density density = choice.Compact ? Look.Compact : Look.Normal;
            return choice.Text == LargestText ? density.Grown(LargestGrowth) : density;
        }

        private static TextSizes SizesOf(string text) => text switch
        {
            LargeText => Look.LargeText,
            LargestText => Look.LargestText,
            _ => Look.NormalText,
        };

        private static float DilateOf(string weight) => weight switch
        {
            MediumWeight => MediumDilate,
            HeavyWeight => HeavyDilate,
            _ => 0f,
        };

        // Gray text moved toward the main text's color, so a theme that passes its contrast rules still does.
        private static Theme Brighter(Theme theme)
        {
            theme.Faint = Color.Lerp(theme.Faint, theme.Dim, FaintToDim);
            theme.Dim = Color.Lerp(theme.Dim, theme.Ink, DimToInk);
            return theme;
        }

        private static LookOption Plain(string key, string label) => new(key, label, string.Empty);

        private static ThemePreset Preset(LookOption option, string hexes, string accent)
        {
            var theme = new Theme { Accent = AccentOf(accent) };
            string[] colors = hexes.Split(' ');
            for (int i = 0; i < PresetOrder.Length; i++) PresetOrder[i](theme, Hex(colors[i]));
            return new ThemePreset(option, theme, accent);
        }

        private static Color Hex(string hex) => RichName.TryParseHex(hex, out Color color) ? color : Color.magenta;
    }
}
