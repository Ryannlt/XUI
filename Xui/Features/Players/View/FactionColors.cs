using System.Collections.Generic;
using Holdfast.Modding;
using UnityEngine;
using Xui.Shared.Panel.View;
using Xui.Shared.Players;

namespace Xui.Features.Players.View
{
    // Ryan's faction colors (2026-11-29), on each row's side stripe and each side's section dot.
    public static class FactionColors
    {
        private static readonly Color Red = new(0.824f, 0.235f, 0.235f);
        private static readonly Color Blue = new(0.235f, 0.431f, 0.824f);
        private static readonly Color Green = new(0.235f, 0.627f, 0.314f);
        private static readonly Color Yellow = new(0.902f, 0.784f, 0.196f);
        private static readonly Color White = new(0.949f, 0.949f, 0.949f);
        private static readonly Color Grey = new(0.549f, 0.549f, 0.549f);
        private static readonly Color Black = new(0.039f, 0.039f, 0.039f);
        private static readonly Color PastelRed = new(0.91f, 0.604f, 0.604f);
        private static readonly Color PastelBlue = new(0.604f, 0.722f, 0.91f);

        private static readonly Dictionary<FactionCountry, Color> Colors = new()
        {
            { FactionCountry.British, Red },
            { FactionCountry.French, Blue },
            { FactionCountry.Russian, Green },
            { FactionCountry.Austrian, Yellow },
            { FactionCountry.Italian, White },
            { FactionCountry.Prussian, Grey },
            { FactionCountry.Spanish, Yellow },
            { FactionCountry.Privateer, Black },
            { FactionResolver.ArBritish, PastelRed },
            { FactionResolver.ArAmerican, PastelBlue },
        };

        public static Color Of(FactionCountry? faction) => faction.HasValue && Colors.TryGetValue(faction.Value, out Color color) ? color : Palette.Faint;
    }
}
