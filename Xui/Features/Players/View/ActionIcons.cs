using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Xui.Features.Players.View
{
    // The Split layout's action icons, drawn once at runtime from strokes on a 16-unit grid like the mockup's SVGs, since the game has no sprite for these actions.
    // A path is polylines split by |, each a run of x y pairs with y down; a single pair is a dot.
    public sealed class ActionIcons
    {
        private const int Pixels = 48;
        private const int Pair = 2;
        private const float Grid = 16f;
        private const float Stroke = 1.8f;
        private const float Half = 0.5f;
        private const float PixelsPerUnit = 100f;
        private const string Bubble = "2 3 14 3 14 11 6 11 3 14 3 11 2 11 2 3";
        private const string Mic = "6 3 10 3 10 9 6 9 6 3 | 4 8 5 10.5 8 12 11 10.5 12 8 | 8 12 8 14";

        private static readonly Dictionary<string, string> Paths = new()
        {
            { "Go to", "8 14 4.5 9 3.5 6.5 4.5 4 8 2.5 11.5 4 12.5 6.5 11.5 9 8 14 | 8 6.5" },
            { "Bring", "3.5 2 3.5 9 5 12.5 8 14 11 12.5 12.5 9 12.5 2 | 3.5 2 6.5 2 6.5 9 8 10.5 9.5 9 9.5 2 12.5 2 | 3.5 5 6.5 5 | 9.5 5 12.5 5" },
            { "To regiment", "6.5 6 6.1 7.1 5 7.5 3.9 7.1 3.5 6 3.9 4.9 5 4.5 6.1 4.9 6.5 6 | 12.5 6 12.1 7.1 11 7.5 9.9 7.1 9.5 6 9.9 4.9 11 4.5 12.1 4.9 12.5 6 | 1.5 13 2.5 10.5 5 9.5 7.5 10.5 8 13 8.5 10.5 11 9.5 13.5 10.5 14.5 13" },
            { "Return", "4 6 10 6 12 7.5 12.5 9.5 11.5 11.5 10 12 6 12 | 6.5 3.5 4 6 6.5 8.5" },
            { "Revive", "8 3 8 13 | 3 8 13 8" },
            { "Slay", "4 4 12 12 | 12 4 4 12" },
            { "Slap", "3 10 6 4 8 8 10 5 13 10 3 10" },
            { "Heal", "8 13 3 8 3 5 5 3 8 5 11 3 13 5 13 8 8 13" },
            { "Message", Bubble },
            { "Chat mute", Bubble + " | 3 3 13 11" },
            { "Chat unmute", Bubble + " | 5 7 7 9 11 5" },
            { "Voice mute", Mic + " | 2 2 14 14" },
            { "Voice unmute", Mic },
            { "Kick", "10 3 13 3 13 13 10 13 | 2 8 10 8 | 7 5 10 8 7 11" },
            { "Ban", "8 2.5 11.9 4.1 13.5 8 11.9 11.9 8 13.5 4.1 11.9 2.5 8 4.1 4.1 8 2.5 | 4 12 12 4" },
            { "Reset team damage", "12 5 10 3.5 8 3 5 4 3 7 3 9 5 12 8 13 11 12 13 9 | 12 2 12 5 9 5" },
            { "All commands", "4 8 | 8 8 | 12 8" },
            { "More", "4 8 | 8 8 | 12 8" },
        };

        private readonly Dictionary<string, Sprite> _made = new();

        // Null for an action with no drawn icon, so the caller falls back to its label.
        public Sprite For(string label)
        {
            if (_made.TryGetValue(label, out Sprite sprite)) return sprite;
            if (!Paths.TryGetValue(label, out string path)) return null;

            var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(Draw(Parse(path)));
            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0, 0, Pixels, Pixels), new Vector2(Half, Half), PixelsPerUnit);
            _made[label] = sprite;
            return sprite;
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

        // White strokes, anti-aliased by each pixel's distance to the nearest line; the Image tints them.
        private static Color32[] Draw(List<float[]> lines)
        {
            var pixels = new Color32[Pixels * Pixels];
            float unit = Grid / Pixels;
            for (int i = 0; i < pixels.Length; i++)
            {
                var point = new Vector2((i % Pixels + Half) * unit, Grid - (i / Pixels + Half) * unit);
                float cover = Mathf.Clamp01((Stroke * Half - Distance(lines, point)) / unit + Half);
                pixels[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(cover * byte.MaxValue));
            }
            return pixels;
        }

        private static float Distance(List<float[]> lines, Vector2 point)
        {
            float nearest = float.MaxValue;
            foreach (float[] line in lines)
            {
                if (line.Length == Pair) nearest = Mathf.Min(nearest, Vector2.Distance(point, At(line, 0)));
                for (int i = 0; i + Pair < line.Length; i += Pair) nearest = Mathf.Min(nearest, ToSegment(point, At(line, i), At(line, i + Pair)));
            }
            return nearest;
        }

        private static Vector2 At(float[] line, int index) => new(line[index], line[index + 1]);

        private static float ToSegment(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 along = to - from;
            float t = Mathf.Clamp01(Vector2.Dot(point - from, along) / Mathf.Max(along.sqrMagnitude, float.Epsilon));
            return Vector2.Distance(point, from + along * t);
        }
    }
}
