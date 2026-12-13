using System;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    // A color as hue (0 to 360), saturation and brightness (0 to 1), the picker's three axes.
    public readonly struct Hsv
    {
        public Hsv(float hue, float saturation, float value)
        {
            Hue = hue;
            Saturation = saturation;
            Value = value;
        }

        public float Hue { get; }
        public float Saturation { get; }
        public float Value { get; }
    }

    // Written by hand, since IL2CPP strips Unity's color helpers from what the game never calls.
    public static class ColorMath
    {
        private const float Turn = 360f;
        private const float Sixth = 60f;
        private const int Sides = 6;
        private const int RedSide = 5;
        private const int GreenSide = 3;
        private const int BlueSide = 1;
        private const float Ramp = 4f;
        private const float GreenStart = 2f;
        private const float BlueStart = 4f;
        private const float LinearBelow = 0.03928f;
        private const float LinearScale = 12.92f;
        private const float GammaOffset = 0.055f;
        private const float GammaScale = 1.055f;
        private const float Gamma = 2.4f;
        private const float RedWeight = 0.2126f;
        private const float GreenWeight = 0.7152f;
        private const float BlueWeight = 0.0722f;
        private const float Flare = 0.05f;

        public static Hsv ToHsv(Color color)
        {
            float max = Math.Max(color.r, Math.Max(color.g, color.b));
            float spread = max - Math.Min(color.r, Math.Min(color.g, color.b));
            return new Hsv(HueOf(color, max, spread), max > 0f ? spread / max : 0f, max);
        }

        public static Color FromHsv(Hsv hsv)
        {
            float Channel(int n)
            {
                float k = (n + hsv.Hue / Sixth) % Sides;
                return hsv.Value - hsv.Value * hsv.Saturation * Math.Max(0f, Math.Min(k, Math.Min(Ramp - k, 1f)));
            }
            return new Color(Channel(RedSide), Channel(GreenSide), Channel(BlueSide));
        }

        // WCAG 2's contrast ratio, from 1 (the same) to 21 (black on white).
        public static float Contrast(Color a, Color b)
        {
            float x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + Flare) / (Math.Min(x, y) + Flare);
        }

        private static float Luminance(Color color) => RedWeight * Linear(color.r) + GreenWeight * Linear(color.g) + BlueWeight * Linear(color.b);

        private static float Linear(float channel) => channel <= LinearBelow ? channel / LinearScale : (float)Math.Pow((channel + GammaOffset) / GammaScale, Gamma);

        private static float HueOf(Color color, float max, float spread)
        {
            if (spread <= 0f) return 0f;
            float sixth = max == color.r ? (color.g - color.b) / spread % Sides : max == color.g ? (color.b - color.r) / spread + GreenStart : (color.r - color.g) / spread + BlueStart;
            return (sixth * Sixth + Turn) % Turn;
        }
    }
}
