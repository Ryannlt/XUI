using System;
using System.Globalization;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Shared.Panel.Join
{
    // Checks one value against what its option declares. Everything a client sends goes through here before your code sees it.
    public static class OptionReader
    {
        public const string On = "true";
        public const string Off = "false";
        private const int PointParts = 2;
        private const int ColorParts = 3;

        public static bool TryRead(PanelOption option, string text, out string value, out string error)
        {
            value = text.Trim();
            error = string.Empty;
            switch (option.Type)
            {
                case OptionTypes.Number: return TryNumber(option, ref value, out error);
                case OptionTypes.Set: return TryChoice(option, ref value, out error);
                case OptionTypes.Flag: return TrySwitch(option, ref value, out error);
                case OptionTypes.Player: return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _) || Fail($"{NameOf(option)} takes a player id.", out error);
                case OptionTypes.Point: return (option.HereValue.Length > 0 && Is(value, option.HereValue)) || AreNumbers(value.Trim('(', ')'), PointParts) || Fail($"{NameOf(option)} takes a point, as (12,-40).", out error);
                case OptionTypes.Color: return AreNumbers(value, ColorParts) || Fail($"{NameOf(option)} takes a color, as 255,60,60.", out error);
                case OptionTypes.Arena: return IsArena(value) || Fail($"{NameOf(option)} takes an arena's number.", out error);
                case OptionTypes.Arenas: return Array.TrueForAll(value.Split(','), IsArena) || Fail($"{NameOf(option)} takes arena numbers, as 1,2.", out error);
                case OptionTypes.Name when !option.Free: return TryChoice(option, ref value, out error);
                default: return true;
            }
        }

        public static string NameOf(PanelOption option) => option.Label.Length > 0 ? option.Label : option.Name;

        public static string TextOf(double number) => number.ToString("0.####", CultureInfo.InvariantCulture);

        public static bool TryNumber(string text, out double number) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && !double.IsNaN(number) && !double.IsInfinity(number);

        private static bool TryNumber(PanelOption option, ref string value, out string error)
        {
            error = string.Empty;
            double min = option.Min ?? double.MinValue, max = option.HardMax ?? option.Max ?? double.MaxValue;
            if (!TryNumber(value, out double number) || number < min || number > max) return Fail($"{NameOf(option)} takes {RangeOf(option)}.", out error);

            value = TextOf(number);
            return true;
        }

        private static string RangeOf(PanelOption option)
        {
            double? max = option.HardMax ?? option.Max;
            if (option.Min == null || max == null) return "a number";
            return $"{TextOf(option.Min.Value)} to {TextOf(max.Value)}";
        }

        // The declared spelling comes back, whatever case was typed.
        private static bool TryChoice(PanelOption option, ref string value, out string error)
        {
            error = string.Empty;
            string typed = value;
            PanelChoice choice = option.Values.Find(c => string.Equals(c.Value, typed, StringComparison.OrdinalIgnoreCase));
            if (choice == null) return Fail($"{NameOf(option)} takes {string.Join(", ", option.Values.ConvertAll(c => c.Value))}.", out error);

            value = choice.Value;
            return true;
        }

        // XUI sends a switch that is on as its option's bare name, and nothing at all for one that is off.
        private static bool TrySwitch(PanelOption option, ref string value, out string error)
        {
            error = string.Empty;
            bool on = Is(value, On) || Is(value, "on") || Is(value, option.Name);
            if (!on && value.Length > 0 && !Is(value, Off) && !Is(value, "off")) return Fail($"{NameOf(option)} takes on or off.", out error);

            value = on ? On : Off;
            return true;
        }

        private static bool IsArena(string text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out _);

        private static bool Is(string value, string word) => string.Equals(value, word, StringComparison.OrdinalIgnoreCase);

        private static bool AreNumbers(string text, int count)
        {
            string[] parts = text.Split(',');
            return parts.Length == count && Array.TrueForAll(parts, part => TryNumber(part, out _));
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
