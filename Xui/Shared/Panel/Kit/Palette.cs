using UnityEngine;

// The house tokens from the holdfast-ui-design skill (tokens.md), at the 2560 x 1440 reference.
namespace Xui.Shared.Panel.Kit
{
    public static class Palette
    {
        private const float WindowAlpha = 0.97f;
        private const float AccentFillAlpha = 0.16f;
        private const float SelectionAlpha = 0.35f;

        public static Color Ink => Look.Current.Theme.Ink;
        public static Color Dim => Look.Current.Theme.Dim;
        public static Color Faint => Look.Current.Theme.Faint;
        public static Color Accent => Look.Current.Theme.Accent;
        public static Color AccentFill => Faded(Accent, AccentFillAlpha);
        public static readonly Color Ok = new(0.498f, 0.82f, 0.545f);
        public static readonly Color Gold = new(0.851f, 0.702f, 0.396f);

        // A refused answer is red in every theme, so a blue accent never hides a refusal.
        public static readonly Color Refused = new(1f, 0.302f, 0.302f);
        public static Color Window => Faded(Look.Current.Theme.Window, WindowAlpha);
        public static Color Rail => Look.Current.Theme.Rail;
        public static Color Raised => Look.Current.Theme.Raised;
        public static Color Line => Look.Current.Theme.Line;
        public static readonly Color Hover = new(1f, 1f, 1f, 0.06f);

        // Selected text in a field: Accent, light enough to read the letters through.
        public static Color Selection => Faded(Accent, SelectionAlpha);

        // The dark label on a solid Accent button: the theme's own Window, opaque.
        public static Color OnAccent => Look.Current.Theme.Window;

        private static Color Faded(Color color, float alpha) => new(color.r, color.g, color.b, alpha);
    }

    public static class Sizes
    {
        public static float Heading => Look.Current.Text.Heading;
        public static float Body => Look.Current.Text.Body;

        // The floor: no kit text is smaller in any look (Ryan, 2026-12-09).
        public const float Floor = 16f;
        public static float Small => Look.Current.Text.Small;

        public static float Gap => Look.Current.Density.Gap;
        public static float Group => Look.Current.Density.Group;
        public static float Pad => Look.Current.Density.Pad;

        public static readonly Vector2 Reference = new(2560f, 1440f);
        public static readonly Vector2 Window = new(1100f, 700f);
        public const float TabBar = 38f;
        public const float Tab = 32f;
        public const float Icon = 22f;
        public const float PageStrip = 32f;
        public static float Row => Look.Current.Density.Row;

        // A list group's pill, inset from the list's sides, with a small gap below; its ends are half its height round, which the 16-radius pill sprite reaches at 16 over half the pill's height.
        private const float PillSpriteRadius = 16f;
        private const float Half = 0.5f;
        public static float PillRow => Look.Current.Density.PillRow;
        public const float PillInset = 10f;
        public const float PillGap = 4f;
        public static float PillCornerScale => PillSpriteRadius / (PillRow * Half);
        public static float Control => Look.Current.Density.Control;
        public const float ButtonMin = 120f;
        public const float ListColumn = 300f;
        public const float OptionColumn = 460f;
        public const float Label = 130f;

        // The option column inside its padding, and an option's control beside its label: what a wrapping row of buttons or toggles may fill.
        public static float OptionInner => OptionColumn - Pad - Pad;
        public static float OptionControl => OptionInner - Label - Group;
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

        // A theme strip's bars, narrower than a swatch, with smaller corners.
        public const float StripBar = 8f;
        public const float StripGap = 2f;
        public const float StripCornerScale = 2f;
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
        public static float Bar => Look.Current.Density.Bar;

        // A band under a bar (filters, a find field): one control with a gap above and below.
        public static float Band => Control + Gap + Gap;
        public static float Segment => Look.Current.Density.Segment;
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
