using System;

namespace Xui.Shared.Panel.Kit
{
    // Keeps a color picker inside what its owner allows (phase 14: only colors that still read): which parts of the square and the hue strip are open, and the open color nearest to where the player aimed.
    public static class ColorFence
    {
        public const int SquareColumns = 24;
        public const int SquareRows = 16;
        public const int HueSamples = 72;
        private const int CoarseSide = 6;
        private const int HalfTurnSamples = HueSamples / 2;
        private const float FullTurn = 360f;
        private const float Half = 0.5f;

        // Open cells of the square at this hue, row by row from the bottom (brightness 0) up, each tested at its center.
        public static bool[] Square(float hue, Func<Hsv, bool> allows)
        {
            var open = new bool[SquareColumns * SquareRows];
            for (int row = 0; row < SquareRows; row++)
            {
                for (int column = 0; column < SquareColumns; column++) open[row * SquareColumns + column] = allows(Cell(hue, (column, row), (SquareColumns, SquareRows)));
            }
            return open;
        }

        // Hues with at least one open color, tested on a coarse square.
        public static bool[] Hues(Func<Hsv, bool> allows)
        {
            var open = new bool[HueSamples];
            for (int i = 0; i < HueSamples; i++) open[i] = AnyOpen(HueAt(i), allows);
            return open;
        }

        // The color itself when open; else the nearest open one at its hue; else the nearest open one at the nearest hue that has any.
        public static Hsv Nearest(Hsv want, Func<Hsv, bool> allows)
        {
            if (allows == null || allows(want)) return want;
            if (TryNearestAt((want.Hue, want), allows, out Hsv near)) return near;
            for (int step = 1; step <= HalfTurnSamples; step++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float hue = (want.Hue + side * step * FullTurn / HueSamples + FullTurn) % FullTurn;
                    if (TryNearestAt((hue, want), allows, out near)) return near;
                }
            }
            return want;
        }

        public static float HueAt(int sample) => (sample + Half) * FullTurn / HueSamples;

        private static bool TryNearestAt((float Hue, Hsv Want) aim, Func<Hsv, bool> allows, out Hsv near)
        {
            (float hue, Hsv want) = aim;
            near = want;
            float best = float.MaxValue;
            for (int row = 0; row < SquareRows; row++)
            {
                for (int column = 0; column < SquareColumns; column++)
                {
                    Hsv cell = Cell(hue, (column, row), (SquareColumns, SquareRows));
                    float apart = Sq(cell.Saturation - want.Saturation) + Sq(cell.Value - want.Value);
                    if (apart >= best || !allows(cell)) continue;
                    best = apart;
                    near = cell;
                }
            }
            return best < float.MaxValue;
        }

        private static bool AnyOpen(float hue, Func<Hsv, bool> allows)
        {
            for (int i = 0; i < CoarseSide * CoarseSide; i++)
            {
                if (allows(Cell(hue, (i % CoarseSide, i / CoarseSide), (CoarseSide, CoarseSide)))) return true;
            }
            return false;
        }

        private static Hsv Cell(float hue, (int Column, int Row) at, (int Columns, int Rows) grid) =>
            new(hue, (at.Column + Half) / grid.Columns, (at.Row + Half) / grid.Rows);

        private static float Sq(float x) => x * x;
    }
}
