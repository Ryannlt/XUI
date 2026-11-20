using System;
using UnityEngine;

namespace Xui.Shared.Panel.View
{
    // WCAG 2 relative luminance and contrast ratio, computed here because IL2CPP strips Unity's rarely used color helpers.
    public static class LabelColor
    {
        private const double Flare = 0.05;
        private const double RedWeight = 0.2126;
        private const double GreenWeight = 0.7152;
        private const double BlueWeight = 0.0722;
        private const double LinearLimit = 0.04045;
        private const double LinearSlope = 12.92;
        private const double GammaOffset = 0.055;
        private const double GammaScale = 1.055;
        private const double Gamma = 2.4;

        public static Color On(Color fill) => Contrast(fill, Palette.OnAccent) >= Contrast(fill, Palette.Ink) ? Palette.OnAccent : Palette.Ink;

        private static double Contrast(Color a, Color b)
        {
            double one = Luminance(a), other = Luminance(b);
            return (Math.Max(one, other) + Flare) / (Math.Min(one, other) + Flare);
        }

        private static double Luminance(Color c) => RedWeight * Linear(c.r) + GreenWeight * Linear(c.g) + BlueWeight * Linear(c.b);

        private static double Linear(float channel) =>
            channel <= LinearLimit ? channel / LinearSlope : Math.Pow((channel + GammaOffset) / GammaScale, Gamma);
    }
}
