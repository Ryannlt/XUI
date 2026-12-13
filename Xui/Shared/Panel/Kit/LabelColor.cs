using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    public static class LabelColor
    {
        // Whichever of the two label colors stands out more on the fill.
        public static Color On(Color fill) => ColorMath.Contrast(fill, Palette.OnAccent) >= ColorMath.Contrast(fill, Palette.Ink) ? Palette.OnAccent : Palette.Ink;
    }
}
