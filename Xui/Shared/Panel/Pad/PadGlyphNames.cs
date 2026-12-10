using System.Collections.Generic;

namespace Xui.Shared.Panel.Pad
{
    public enum PadFamily
    {
        Xbox,
        PlayStation,
        Other,
    }

    // Where each pad button's picture sits in the game's own pad sheets, which name every glyph the same on every pad (probe, 2026-12-10).
    // The buttons follow PadReader.BindingOf: Press is the bottom face button, Find the top one, the page buttons the triggers.
    public static class PadGlyphNames
    {
        public const string DPad = "DPad";
        public const string DPadAcross = "DPad-LR";
        public const string DPadUpDown = "DPad-UD";

        private const string XboxPress = "A";
        private const string PlayStationPress = "Cross";

        // The family from what the pad prints on its bottom face button; any other pad (a Nintendo one prints B there) keeps the drawn badges.
        public static PadFamily FamilyOf(string pressLabel) => pressLabel == XboxPress ? PadFamily.Xbox : pressLabel == PlayStationPress ? PadFamily.PlayStation : PadFamily.Other;

        // Null for a family the game has no sheet of ours for.
        public static string SheetOf(PadFamily family)
        {
            if (family == PadFamily.Other) return null;
            return family == PadFamily.PlayStation ? "DualSense-Filled" : "Xbox-SpriteSheet-Filled";
        }

        public static string Of(PadButton button)
        {
            switch (button)
            {
                case PadButton.Press: return "Button-South";
                case PadButton.Back: return "Button-East";
                case PadButton.Delete: return "Button-West";
                case PadButton.Find:
                case PadButton.Space: return "Button-North";
                case PadButton.PreviousTab: return "Shoulder-Left";
                case PadButton.NextTab: return "Shoulder-Right";
                case PadButton.PreviousSection:
                case PadButton.Shift: return "Trigger-Left";
                case PadButton.NextSection: return "Trigger-Right";
                case PadButton.Run: return "Start";
                default: return DPad;
            }
        }

        // A hint's d-pad buttons are one glyph: the across or up-down glyph when they keep to one axis, the whole pad otherwise.
        public static string DirectionsOf(IEnumerable<PadButton> buttons)
        {
            bool across = false, upDown = false;
            foreach (PadButton button in buttons)
            {
                across |= button == PadButton.Left || button == PadButton.Right;
                upDown |= button == PadButton.Up || button == PadButton.Down;
            }
            if (across == upDown) return DPad;
            return across ? DPadAcross : DPadUpDown;
        }
    }
}
