using System;
using System.Globalization;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    // A color option's value on the wire: "r,g,b", each 0 to 255, the way config files write colors.
    public static class RgbText
    {
        private const float Channel = 255f;
        private const int Parts = 3;

        public static bool TryRead(string text, out Color color)
        {
            color = default;
            string[] parts = (text ?? string.Empty).Split(',');
            if (parts.Length != Parts) return false;

            var channels = new float[Parts];
            for (int i = 0; i < Parts; i++)
            {
                if (!int.TryParse(parts[i].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value > Channel) return false;
                channels[i] = value / Channel;
            }
            color = new Color(channels[0], channels[1], channels[2]);
            return true;
        }

        public static string Of(Color color) => $"{Byte(color.r)},{Byte(color.g)},{Byte(color.b)}";

        private static string Byte(float channel) => ((int)Math.Round(Math.Max(0f, Math.Min(1f, channel)) * Channel)).ToString(CultureInfo.InvariantCulture);
    }
}
