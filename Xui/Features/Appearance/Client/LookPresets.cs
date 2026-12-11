using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Appearance.Client
{
    // A pick in a list: its saved key, its label and the line the help column shows for it.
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

    // A preset theme and the accent it starts with.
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

    // The presets agreed in the mockup (Ryan, 2026-12-10, appearance.html), and four more so every accent leads a theme: every one keeps 4.5:1 for text and Accent on Window and Raised.
    // Slate, Field, Midnight and Ember have Raised a touch darker than first drawn, so today's red still passes on them.
    public static class LookPresets
    {
        public const string DefaultTheme = "holdfast";
        public const string Custom = "custom";
        public const string DefaultAccent = "red";
        public const string NormalText = "normal";
        public const string LargeText = "large";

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
            new(new LookOption(DefaultTheme, "Holdfast", "Today's look: dark plum with a red accent."), Look.Holdfast, DefaultAccent),
            Preset(new LookOption("slate", "Slate", "Cool blue-gray."), "#eef1f4 #98a2ae #5f6873 #14171c #0c0e12 #1d2128 #343c47", "blue"),
            Preset(new LookOption("field", "Field", "Olive and khaki, like a field tent."), "#efeee4 #a19e88 #6a6853 #171812 #0e0f0a #202219 #3a3c2f", DefaultAccent),
            Preset(new LookOption("contrast", "High contrast", "Black, with brighter secondary text and lines."), "#ffffff #c8c8c8 #8a8a8a #050505 #000000 #1a1a1a #6a6a6a", DefaultAccent),
            Preset(new LookOption("midnight", "Midnight", "Deep navy."), "#eaeef8 #959fb8 #5b6480 #11151f #0a0d16 #1b2134 #2f3852", "blue"),
            Preset(new LookOption("ember", "Ember", "Warm brown, like a campfire."), "#f4ece6 #a9978d #6f625a #1a1411 #110d0a #29201b #40342d", DefaultAccent),
            Preset(new LookOption("harbor", "Harbor", "Dark sea green with a teal accent."), "#eaf3f2 #93a8a6 #5c6d6b #10181a #0a1012 #192426 #2c3b3d", "teal"),
            Preset(new LookOption("royal", "Royal", "Deep purple with a violet accent."), "#f0ecf6 #a299b3 #675f78 #15121d #0d0b13 #211c2c #352e45", "violet"),
            Preset(new LookOption("rosewood", "Rosewood", "Dark wine with a rose accent."), "#f6ecef #ab959c #705c63 #1c1215 #120b0d #2a1c20 #422f35", "rose"),
            Preset(new LookOption("pine", "Pine", "Deep forest green with a blue accent."), "#ecf5ef #93aa9b #5a6e61 #0e1812 #08100b #16241b #2a3f31", "blue"),
        };

        public static readonly LookOption CustomOption = new(Custom, "Custom", "Your own colors, starting from the theme you had.");

        public static bool IsTheme(string key) => key == Custom || PresetOf(key) != null;

        public static bool IsAccent(string key) => Has(Accents, a => a.Option.Key == key);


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

        // The colors a choice draws with: the player's own when Custom, else the preset with the picked accent.
        public static Theme ThemeOf(LookChoice choice)
        {
            if (choice.IsCustom) return choice.Custom.Copy();
            Theme theme = (PresetOf(choice.Theme) ?? Themes[0]).Theme.Copy();
            theme.Accent = AccentOf(choice.Accent);
            return theme;
        }

        public static LookValues Build(LookChoice choice) => new()
        {
            Theme = ThemeOf(choice),
            Density = choice.Compact ? Look.Compact : Look.Normal,
            Text = choice.Text == LargeText ? Look.LargeText : Look.NormalText,
            TextFace = choice.Font,
            HeadingFace = choice.Heading,
            Spot = choice.Spot,
        };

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
