using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    // A white icon drawn at runtime from strokes on a 16-unit grid, for what the game has no sprite for.
    // A path is polylines split by |, each a run of x y pairs with y down; a single pair is a dot.
    public static class StrokeIcon
    {
        public const float Bold = 1.8f;
        public const float Fine = 1f;

        // Twice the size the icons are shown at, so they shrink evenly.
        private const int Pixels = 64;
        private const int Pair = 2;
        private const float Grid = 16f;
        private const float Half = 0.5f;

        // The sprite lives as long as the shapes it was drawn with.
        public static Sprite Draw(Shapes shapes, string path, float stroke = Bold)
        {
            List<float[]> lines = Parse(path);
            return shapes.Draw(Pixels, pixel => AlphaAt(lines, pixel, stroke));
        }

        private static List<float[]> Parse(string path)
        {
            var lines = new List<float[]>();
            foreach (string part in path.Split('|'))
            {
                string[] words = part.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                lines.Add(Array.ConvertAll(words, word => float.Parse(word, CultureInfo.InvariantCulture)));
            }
            return lines;
        }

        private static float AlphaAt(List<float[]> lines, Vector2 pixel, float stroke)
        {
            const float unit = Grid / Pixels;
            var point = new Vector2((pixel.x + Half) * unit, Grid - (pixel.y + Half) * unit);
            return Mathf.Clamp01((stroke * Half - Distance(lines, point)) / unit + Half);
        }

        private static float Distance(List<float[]> lines, Vector2 point)
        {
            float nearest = float.MaxValue;
            foreach (float[] line in lines)
            {
                if (line.Length == Pair) nearest = Mathf.Min(nearest, Vector2.Distance(point, At(line, 0)));
                for (int i = 0; i + Pair < line.Length; i += Pair) nearest = Mathf.Min(nearest, Coverage.ToSegment(point, At(line, i), At(line, i + Pair)));
            }
            return nearest;
        }

        private static Vector2 At(float[] line, int index) => new(line[index], line[index + 1]);
    }
}
