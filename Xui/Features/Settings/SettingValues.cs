using System;
using System.Collections.Generic;
using System.Globalization;

namespace Xui.Features.Settings
{
    // A value checked for its setting: as the game's set reads it, or why it can't be sent.
    public readonly struct CheckedValue
    {
        public CheckedValue(string value, string error)
        {
            Value = value;
            Error = error;
        }

        public string Value { get; }

        public string Error { get; }

        public bool IsValid => Error.Length == 0;
    }

    // What a value may be for each kind, written the way the game's set reads it.
    // Bools must be True or False (Convert.ToBoolean refuses 1 and 0), and numbers go invariant, with a point.
    public static class SettingValues
    {
        public const string True = "True";
        public const string False = "False";
        private const int MaxText = 200;
        private const int PairSize = 2;
        private const double SameNumber = 1e-6;
        private const double Whole = 1e-9;
        private const string Reset = "reset";
        private static readonly string[] Sides = { "attackers", "defenders", "both" };
        private static readonly char[] Forbidden = { ';', '"', '\n', '\r' };

        public static CheckedValue Check(SettingSpec setting, string value)
        {
            string normalized = (value ?? string.Empty).Trim();
            bool valid = TryNormalize(setting, ref normalized, out string error);
            return new CheckedValue(valid ? normalized : string.Empty, valid ? string.Empty : error);
        }

        private static bool TryNormalize(SettingSpec setting, ref string normalized, out string error)
        {
            switch (setting.Kind)
            {
                case SettingKind.Switch: return TrySwitch(ref normalized, out error);
                case SettingKind.Choice: return TryChoice(setting, ref normalized, out error);
                case SettingKind.Count: return TryNumber(ref normalized, true, out error);
                case SettingKind.Range:
                case SettingKind.Free: return TryNumber(ref normalized, false, out error);
                case SettingKind.Sides: return TrySides(normalized, out error) && IsPlain(normalized, out error);
                case SettingKind.Classes: return TryClasses(setting, normalized, out error) && IsPlain(normalized, out error);
                default: return IsPlain(normalized, out error);
            }
        }

        // Two values are the same setting when they read the same, or are the same number.
        public static bool Same(string a, string b)
        {
            if (string.Equals(a ?? string.Empty, b ?? string.Empty, StringComparison.OrdinalIgnoreCase)) return true;

            return TryRead(a, out double x) && TryRead(b, out double y) && Math.Abs(x - y) < SameNumber;
        }

        public static bool TryRead(string text, out double value) =>
            double.TryParse((text ?? string.Empty).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        public static string Write(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

        private static bool TrySwitch(ref string value, out string error)
        {
            string word = value.ToLowerInvariant();
            bool on = word == "true" || word == "on" || word == "1";
            bool off = word == "false" || word == "off" || word == "0";
            error = on || off ? string.Empty : "A switch is True or False.";
            if (on || off) value = on ? True : False;
            return on || off;
        }

        private static bool TryChoice(SettingSpec setting, ref string value, out string error)
        {
            string typed = value;
            SettingChoice choice = Array.Find(setting.Choices, c => string.Equals(c.Value, typed, StringComparison.OrdinalIgnoreCase));
            error = choice == null ? $"{setting.Label} takes {string.Join(", ", Array.ConvertAll(setting.Choices, c => c.Value))}." : string.Empty;
            if (choice != null) value = choice.Value;
            return choice != null;
        }

        private static bool TryNumber(ref string value, bool whole, out string error)
        {
            bool ok = TryRead(value, out double number) && !double.IsNaN(number) && !double.IsInfinity(number) && (!whole || Math.Abs(number % 1) < Whole);
            error = ok ? string.Empty : whole ? "That needs a whole number." : "That needs a number, written with a point.";
            if (ok) value = Write(number);
            return ok;
        }

        // 'attackers 20 defenders 10', 'both 15', 'defenders reset' or 'reset'.
        private static bool TrySides(string value, out string error)
        {
            error = "Write it as attackers 20 defenders 10, both 15, defenders reset, or reset.";
            string[] words = Words(value);
            if (words.Length == 1) return IsReset(words[0]);
            if (words.Length == 0 || words.Length % PairSize != 0) return false;

            for (int i = 0; i < words.Length; i += PairSize)
            {
                if (!IsSide(words[i]) || !(IsReset(words[i + 1]) || int.TryParse(words[i + 1], out int cap) && cap >= 0)) return false;
            }
            error = string.Empty;
            return true;
        }

        // One side then its classes ('defenders Surgeon Carpenter'), a side then reset, or reset.
        private static bool TryClasses(SettingSpec setting, string value, out string error)
        {
            error = setting.IsReadOnly ? "Closed classes follow Open classes." : "Write it as a side, then class names or reset.";
            if (setting.IsReadOnly) return false;

            string[] words = Words(value);
            if (words.Length == 1) return IsReset(words[0]);
            if (words.Length < PairSize || !IsSide(words[0])) return false;

            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SettingChoice choice in SettingsCatalog.Classes()) known.Add(choice.Value);
            for (int i = 1; i < words.Length; i++)
            {
                if (!known.Contains(words[i]) && !(words.Length == PairSize && IsReset(words[i]))) return false;
            }
            error = string.Empty;
            return true;
        }

        private static bool IsPlain(string value, out string error)
        {
            bool ok = value.Length > 0 && value.Length <= MaxText && value.IndexOfAny(Forbidden) < 0;
            error = ok ? string.Empty : "That value is empty, too long, or holds a ; or a quote.";
            return ok;
        }

        private static string[] Words(string value) => value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        private static bool IsReset(string word) => string.Equals(word, Reset, StringComparison.OrdinalIgnoreCase);

        private static bool IsSide(string word) => Array.Exists(Sides, s => string.Equals(s, word, StringComparison.OrdinalIgnoreCase));
    }
}
