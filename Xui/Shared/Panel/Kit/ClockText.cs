using System;
using System.Globalization;

namespace Xui.Shared.Panel.Kit
{
    // Seconds as a round clock shows them, m:ss, and back from either m:ss or plain seconds.
    public static class ClockText
    {
        private const int Minute = 60;
        private const int MinutesAndSeconds = 2;

        public static string Of(double seconds)
        {
            int whole = (int)Math.Round(Math.Max(0d, seconds));
            return $"{(whole / Minute).ToString(CultureInfo.InvariantCulture)}:{(whole % Minute).ToString("00", CultureInfo.InvariantCulture)}";
        }

        public static bool TryRead(string text, out double seconds)
        {
            seconds = 0;
            string[] parts = (text ?? string.Empty).Trim().Split(':');
            if (parts.Length > MinutesAndSeconds) return false;

            int minutes = 0;
            if (parts.Length == MinutesAndSeconds && !Whole(parts[0], out minutes)) return false;
            if (!Whole(parts[parts.Length - 1], out int rest) || (parts.Length == MinutesAndSeconds && rest >= Minute)) return false;

            seconds = minutes * Minute + rest;
            return true;
        }

        private static bool Whole(string text, out int value) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
