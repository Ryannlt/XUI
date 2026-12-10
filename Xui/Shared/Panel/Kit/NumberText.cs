using System;
using System.Globalization;

namespace Xui.Shared.Panel.Kit
{
    // A number as the rc takes it: no trailing zero, a dot whatever the player's locale.
    public static class NumberText
    {
        private const int MostDecimals = 3;
        private const double Tolerance = 1e-9;
        private const double Ten = 10;

        // Tenths at most, when the server gave no step.
        public static string Of(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        // As many decimals as the step has, so a step of 0.25 keeps its hundredths and a step of 5 shows whole numbers.
        public static string Of(double value, double step) => value.ToString(FormatFor(step), CultureInfo.InvariantCulture);

        // A typed number in any locale's hands, read with a dot as the rc writes it.
        public static bool TryRead(string text, out double value) => double.TryParse((text ?? string.Empty).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        private static string FormatFor(double step)
        {
            int decimals = 0;
            double scaled = Math.Abs(step);
            while (decimals < MostDecimals && Math.Abs(scaled - Math.Round(scaled)) > Tolerance)
            {
                scaled *= Ten;
                decimals++;
            }
            return decimals == 0 ? "0" : "0." + new string('#', decimals);
        }
    }
}
