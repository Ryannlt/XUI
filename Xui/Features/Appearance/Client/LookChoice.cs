using System;
using System.Collections.Generic;
using System.Globalization;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Appearance.Client
{
    // Kept in PlayerPrefs as one line: theme=slate;accent=blue;text=large;...
    // A key it doesn't know, or a value that won't read, leaves that pick at its default.
    public sealed class LookChoice
    {
        private const char PairSeparator = ';';
        private const char KeySeparator = '=';
        private const char ColorSeparator = ',';
        private const string On = "1";

        public string Theme { get; set; } = LookPresets.DefaultTheme;
        public string Accent { get; set; } = LookPresets.DefaultAccent;
        public string Text { get; set; } = LookPresets.Normal;
        public string Weight { get; set; } = LookPresets.Normal;
        public string Gray { get; set; } = LookPresets.Normal;

        // A loaded game font's family; empty is XUI's own face, and for headings the text face.
        public string Font { get; set; } = string.Empty;
        public string Heading { get; set; } = string.Empty;
        public bool Compact { get; set; }
        public bool KeyHint { get; set; } = true;

        // -1 until a spot is picked: the window stays where it was dragged.
        public int Spot { get; set; } = -1;

        // The player's own colors, in ThemeRoles order; null until they first pick Custom.
        public Theme Custom { get; set; }

        public bool IsCustom => Theme == LookPresets.Custom && Custom != null;

        public LookChoice Copy()
        {
            var copy = (LookChoice)MemberwiseClone();
            copy.Custom = Custom?.Copy();
            return copy;
        }

        public string Format()
        {
            var pairs = new List<string>
            {
                Pair("theme", Theme), Pair("accent", Accent), Pair("text", Text), Pair("weight", Weight), Pair("gray", Gray), Pair("font", Font), Pair("heading", Heading),
                Pair("compact", Flag(Compact)), Pair("hint", Flag(KeyHint)), Pair("spot", Spot.ToString(CultureInfo.InvariantCulture)),
            };
            if (Custom != null) pairs.Add(Pair("custom", CustomText(Custom)));
            return string.Join(PairSeparator.ToString(), pairs);
        }

        public static LookChoice Parse(string text)
        {
            var choice = new LookChoice();
            if (string.IsNullOrEmpty(text)) return choice;

            foreach (string pair in text.Split(PairSeparator))
            {
                int split = pair.IndexOf(KeySeparator);
                if (split > 0) choice.Read(pair.Substring(0, split).Trim(), pair.Substring(split + 1).Trim());
            }
            return choice;
        }

        private void Read(string key, string value)
        {
            switch (key)
            {
                case "theme": Theme = LookPresets.IsTheme(value) ? value : Theme; break;
                case "accent": Accent = LookPresets.IsAccent(value) ? value : Accent; break;
                case "text": Text = LookPresets.Known(LookPresets.TextSizes, value); break;
                case "weight": Weight = LookPresets.Known(LookPresets.Weights, value); break;
                case "gray": Gray = LookPresets.Known(LookPresets.Grays, value); break;
                case "font": Font = Fonts.FamilyOf(value); break;
                case "heading": Heading = Fonts.FamilyOf(value); break;
                case "compact": Compact = value == On; break;
                case "hint": KeyHint = value == On; break;
                case "spot": Spot = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int spot) && spot >= -1 && spot < Pickers.SpotCount ? spot : -1; break;
                case "custom": Custom = ReadCustom(value) ?? Custom; break;
            }
        }

        private static string Flag(bool on) => on ? On : "0";

        private static string Pair(string key, string value) => key + KeySeparator + value;

        private static string CustomText(Theme theme)
        {
            var hexes = new List<string>();
            foreach (ThemeRole role in ThemeRoles.All) hexes.Add(RichName.Hex(role.Get(theme)));
            return string.Join(ColorSeparator.ToString(), hexes);
        }

        private static Theme ReadCustom(string text)
        {
            string[] hexes = text.Split(ColorSeparator);
            if (hexes.Length != ThemeRoles.All.Count) return null;

            Theme theme = Look.Holdfast.Copy();
            for (int i = 0; i < hexes.Length; i++)
            {
                if (!RichName.TryParseHex(hexes[i], out UnityEngine.Color color)) return null;
                ThemeRoles.All[i].Set(theme, color);
            }
            ThemeRoles.Derive(theme);
            return theme;
        }
    }
}
