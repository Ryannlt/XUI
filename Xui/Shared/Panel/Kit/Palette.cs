using UnityEngine;

// The house tokens from the holdfast-ui-design skill (tokens.md), at the 2560 x 1440 reference.
namespace Xui.Shared.Panel.Kit
{
    public static class Palette
    {
        public static readonly Color Ink = new(0.949f, 0.925f, 0.937f);
        public static readonly Color Dim = new(0.604f, 0.561f, 0.588f);
        public static readonly Color Faint = new(0.42f, 0.384f, 0.416f);
        public static readonly Color Accent = new(1f, 0.235f, 0.235f);
        public static readonly Color AccentFill = new(1f, 0.235f, 0.235f, 0.16f);
        public static readonly Color Ok = new(0.498f, 0.82f, 0.545f);
        public static readonly Color Gold = new(0.851f, 0.702f, 0.396f);
        public static readonly Color Window = new(0.11f, 0.09f, 0.106f, 0.97f);
        public static readonly Color Rail = new(0.071f, 0.055f, 0.067f);
        public static readonly Color Raised = new(0.149f, 0.125f, 0.153f);
        public static readonly Color Line = new(0.227f, 0.188f, 0.22f);
        public static readonly Color Hover = new(1f, 1f, 1f, 0.06f);

        // Selected text in a field: Accent, light enough to read the letters through.
        public static readonly Color Selection = new(1f, 0.235f, 0.235f, 0.35f);

        // The dark label on a solid Accent button (the mockup's #1c171b).
        public static readonly Color OnAccent = new(0.11f, 0.09f, 0.106f);
    }

    public static class Sizes
    {
        public const float Heading = 22f;
        public const float Body = 18f;

        // The floor: no kit text is smaller (Ryan, 2026-12-09).
        public const float Small = 16f;

        public const float Gap = 6f;
        public const float Group = 16f;
        public const float Pad = 16f;

        public static readonly Vector2 Reference = new(2560f, 1440f);
        public static readonly Vector2 Window = new(1100f, 700f);
        public const float TabBar = 38f;
        public const float Tab = 32f;
        public const float Icon = 22f;
        public const float PageStrip = 32f;
        public const float Row = 32f;

        // A list group's pill, inset from the list's sides, with a small gap below; its ends are half its height round, which the 16-radius pill sprite reaches at 16 / 19.
        public const float PillRow = 38f;
        public const float PillInset = 10f;
        public const float PillGap = 4f;
        public const float PillCornerScale = 16f / 19f;
        public const float Control = 40f;
        public const float ButtonMin = 120f;
        public const float ListColumn = 300f;
        public const float OptionColumn = 460f;
        public const float Label = 130f;

        // The option column inside its padding, and an option's control beside its label: what a wrapping row of buttons or toggles may fill.
        public const float OptionInner = OptionColumn - Pad * 2f;
        public const float OptionControl = OptionInner - Label - Group;
        public const float Wire = 36f;
        public const float Corner = 8f;
        public const float Close = 26f;
        public const float NumberBox = 84f;
        public const float Slant = 12f;
        public const float Underline = 3f;
        public const float Border = 1f;
        public const float Swatch = 16f;

        // A swatch's corners are half the house corner (the mockup's r / 2), so its sprite is drawn at twice the density.
        public const float SwatchCornerScale = 2f;
        public const float FaceInset = 12f;
        public const float SwatchGap = 8f;
        public const float Thumb = 20f;
        public const float Track = 10f;
        public const float BubbleLane = 22f;
        public const float BubbleGap = 2f;
        public const float BubblePad = 6f;

        // A Small line needs about 20 to show at all: a TMP box shorter than its line hides it.
        public const float EndsHeight = 20f;
        public const float SliderMargin = 4f;

        // The bubble lane, the thumb and the min and max under it, so a slider's row holds all of it and the next row's bubble clears it.
        public const float ValueSlider = BubbleLane + Thumb + EndsHeight + BubbleGap * 2f + SliderMargin * 2f;

        // The bars across a tab (modes, search, Apply), the same on every tab (survey 2026-12-09: one tab had 64).
        public const float Bar = 54f;

        // A band under a bar (filters, a find field): one control with a gap above and below.
        public const float Band = Control + Gap + Gap;
        public const float Segment = 34f;
        public const float Chip = 26f;
        public const float Search = 260f;
        public const float Header = 30f;
        public const float Section = 28f;

        // A table row's buttons, smaller than a slanted one so a row of them fits beside the cells.
        public const float CompactButton = 28f;
        public const float IconButton = 32f;
        public const float CellGap = 10f;
        public const float Stripe = 3f;
        public const float Unit = 26f;
        public const float Caret = 12f;

        // A row under a group sits inside the pill's width, so a picked row never looks wider than its group (Ryan, 2026-12-09).
        public const float RowInset = PillInset + 10f;

        // The ring of an armed confirm and of the pad's selection, drawn as geometry so it is one width all round.
        public const float Ring = 1.5f;

        // A form's label column on a padded settings screen (Bans' Rules, Logs' Setup).
        public const float FormLabel = 170f;

        // Between a row's own compact buttons (Players' quick actions, Logs' and module tables' row actions).
        public const float ActionGap = 3f;

        // A status dot (online, live), round since the font has no bullet.
        public const float Dot = 10f;
    }
}
