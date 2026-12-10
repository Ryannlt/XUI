using System.Collections.Generic;
using Xui.Shared.Panel.Kit;

namespace Xui.Shared.Panel.Pad
{
    public enum PadMode
    {
        Window,
        Popup,
        Keyboard,
    }

    public enum PressKind
    {
        Press,
        Slide,
        Type,
    }

    // What the wire strip says the pad buttons do here; each word is what that press does at the current selection (Ryan, 2026-12-07).
    public readonly struct PadHintContext
    {
        public PadHintContext(PadMode mode, PressKind press, BackAction back, bool hasSections)
        {
            Mode = mode;
            Press = press;
            Back = back;
            HasSections = hasSections;
        }

        public PadMode Mode { get; }
        public PressKind Press { get; }
        public BackAction Back { get; }
        public bool HasSections { get; }
    }

    // One hint: the buttons drawn side by side, then the word.
    public readonly struct PadHint
    {
        public PadHint(string word, params PadButton[] buttons)
        {
            Word = word;
            Buttons = buttons;
        }

        public string Word { get; }
        public PadButton[] Buttons { get; }
    }

    public static class PadHints
    {
        public const string FavoriteWord = "Favorite";

        public static List<PadHint> For(PadHintContext context)
        {
            if (context.Mode == PadMode.Keyboard)
                return new List<PadHint> { new("Delete", PadButton.Delete), new("Space", PadButton.Space), new("Shift", PadButton.Shift), new("Done", PadButton.Run), new(BackWord(context.Back), PadButton.Back) };

            var hints = new List<PadHint> { PressHint(context.Press), new(BackWord(context.Back), PadButton.Back) };
            if (context.Mode == PadMode.Popup) return hints;

            hints.Add(new PadHint("Tabs", PadButton.PreviousTab, PadButton.NextTab));
            if (context.HasSections) hints.Add(new PadHint("Sections", PadButton.PreviousSection, PadButton.NextSection));
            hints.Add(new PadHint("Find", PadButton.Find));
            return hints;
        }

        public static string BackWord(BackAction back)
        {
            switch (back)
            {
                case BackAction.CloseKeyboard: return "Cancel";
                case BackAction.ClosePopup: return "Close list";
                case BackAction.LeaveColumn: return "Back";
                case BackAction.CloseGroup: return "Fold group";
                default: return "Close panel";
            }
        }

        private static PadHint PressHint(PressKind press)
        {
            if (press == PressKind.Slide) return new PadHint("Change", PadButton.Left, PadButton.Right);
            return new PadHint(press == PressKind.Type ? "Type" : "Select", PadButton.Press);
        }
    }
}
