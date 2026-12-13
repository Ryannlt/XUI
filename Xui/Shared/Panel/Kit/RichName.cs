using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    // Every name sits inside noparse, so only the kit's own color tags are read as markup.
    public static class RichName
    {
        private const string PlainEnd = "</noparse>";
        private const int HexLength = 7;
        private const int RedShift = 16;
        private const int GreenShift = 8;
        private const int ByteMask = 0xFF;

        public static string Tagged(string name)
        {
            string trimmed = (name ?? string.Empty).Trim();
            int close = trimmed.StartsWith("[", StringComparison.Ordinal) ? trimmed.IndexOf(']') : -1;
            if (close < 0) return Plain(trimmed);

            return $"{Colored(Plain(trimmed.Substring(1, close - 1)), Palette.Gold)} {Plain(trimmed.Substring(close + 1).Trim())}";
        }

        public static string Bot(string name) => $"{Tagged(name)} {Colored("bot", Palette.Dim)}";

        public static string Colored(string rich, Color color) => $"<color={HexOf(color)}>{rich}</color>";

        // Rows of tags and bots ask for the same few palette colors on every redraw, so each color's hex is written once.
        private static readonly Dictionary<Color, string> Hexes = new();

        private static string HexOf(Color color)
        {
            if (!Hexes.TryGetValue(color, out string hex)) Hexes[color] = hex = Hex(color);
            return hex;
        }

        public static string Plain(string text) => $"<noparse>{WithoutEnd(text ?? string.Empty)}</noparse>";

        // Over and over, since taking one out of the middle of another would leave a whole one, and in any case, since TextMeshPro reads tags that way.
        private static string WithoutEnd(string text)
        {
            int at = text.IndexOf(PlainEnd, StringComparison.OrdinalIgnoreCase);
            while (at >= 0)
            {
                text = text.Remove(at, PlainEnd.Length);
                at = text.IndexOf(PlainEnd, StringComparison.OrdinalIgnoreCase);
            }
            return text;
        }

        // Written by hand, since IL2CPP strips ColorUtility from what the game never calls.
        public static string Hex(Color color) => $"#{Byte(color.r):X2}{Byte(color.g):X2}{Byte(color.b):X2}";

        // Hex's inverse, "#RRGGBB" only, read by hand for the same reason.
        public static bool TryParseHex(string text, out Color color)
        {
            color = default;
            if (text == null || text.Length != HexLength || text[0] != '#' || !int.TryParse(text.Substring(1), NumberStyles.HexNumber, null, out int rgb)) return false;

            color = new Color(((rgb >> RedShift) & ByteMask) / (float)ByteMask, ((rgb >> GreenShift) & ByteMask) / (float)ByteMask, (rgb & ByteMask) / (float)ByteMask);
            return true;
        }

        private static int Byte(float channel) => (int)Math.Round(Math.Max(0f, Math.Min(1f, channel)) * byte.MaxValue);
    }
}
