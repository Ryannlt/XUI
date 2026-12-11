using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Appearance.Client
{
    // The holdfast-ui-design contrast rules a theme must keep: text and Accent at 4.5:1 on Background and Panels, the pad's Gold ring at 3:1.
    // A custom theme that breaks one is named in words and never used or saved until it is fixed.
    public static class ThemeRules
    {
        public const float TextContrast = 4.5f;
        public const float MarkContrast = 3f;

        public static List<string> Problems(Theme theme)
        {
            var problems = new List<string>();
            foreach ((string name, Color back) in new[] { ("Background", theme.Window), ("Panels", theme.Raised) })
            {
                foreach ((string Name, Color Color) front in new[] { ("Text", theme.Ink), ("Secondary text", theme.Dim), ("Accent", theme.Accent), ("Refused red", Palette.Refused), ("Ok green", Palette.Ok) })
                    Add(problems, Problem(front, (name, back), TextContrast));
            }
            Add(problems, Problem(("The pad's Gold ring", Palette.Gold), ("Panels", theme.Raised), MarkContrast));
            return problems;
        }

        // The same rules as Problems with no words built, for the picker, which asks a few thousand times per redraw.
        public static bool Passes(Theme theme)
        {
            foreach (Color back in new[] { theme.Window, theme.Raised })
            {
                if (!Reads(theme.Ink, back) || !Reads(theme.Dim, back) || !Reads(theme.Accent, back) || !Reads(Palette.Refused, back) || !Reads(Palette.Ok, back)) return false;
            }
            return ColorMath.Contrast(Palette.Gold, theme.Raised) >= MarkContrast;
        }

        private static bool Reads(Color front, Color back) => ColorMath.Contrast(front, back) >= TextContrast;

        private static void Add(List<string> problems, string problem)
        {
            if (problem != null) problems.Add(problem);
        }

        private static string Problem((string Name, Color Color) front, (string Name, Color Color) back, float needed)
        {
            float ratio = ColorMath.Contrast(front.Color, back.Color);
            return ratio >= needed ? null : $"{front.Name} on {back.Name} is {Ratio(ratio)}, needs {Ratio(needed)}";
        }

        private static string Ratio(float ratio) => ratio.ToString("0.0", CultureInfo.InvariantCulture) + ":1";
    }
}
