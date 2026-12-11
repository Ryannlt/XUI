using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.Kit
{
    [Flags]
    public enum Corners
    {
        None = 0,
        TopLeft = 1,
        TopRight = 2,
        BottomLeft = 4,
        BottomRight = 8,
        Top = TopLeft | TopRight,
        Bottom = BottomLeft | BottomRight,
        All = Top | Bottom,
    }

    // Every shape the panel draws, made at runtime as white 9-sliced sprites and tinted per Image: a mod ships no sprite for its panel.
    // A box rounds only the corners asked for, as the mockup's wire strip rounds its bottom and the body only its top right.
    public sealed class Shapes : IDisposable
    {
        private const int Corner = 8;
        private const int PillRadius = 16;
        private const float Edge = 1f;
        private const float PixelsPerUnit = 100f;
        private const float PixelCenter = 0.5f;
        private const int Doubled = 2;
        private const int StarSize = 48;
        private const int StarSamples = 4;
        private const int StarPoints = 10;
        private const float StarInner = 0.45f;
        private const float StarRing = 4f;
        private const float StarTurn = 36f;
        private const float StarTop = 90f;

        // The chevron is drawn at three times its size on screen (Sizes.Caret), so its 2-unit stroke is anti-aliased once, the same wherever it sits.
        private const int ChevronSize = 36;
        private const float ChevronStroke = 6f;
        private const float ChevronBack = 11f;
        private const float ChevronTip = 25f;
        private const float ChevronEnd = 4f;

        // The color picker's ramps, wide enough that bilinear filtering shows no steps across a 240-unit square.
        private const int RampSize = 256;
        private const float FullTurn = 360f;

        private readonly List<Object> _made = new();
        private readonly Dictionary<(Corners, bool), Sprite> _boxes = new();
        private Sprite _star;
        private Sprite _starOutline;
        private Sprite _chevron;
        private Sprite _whiteAcross;
        private Sprite _blackUp;
        private Sprite _hues;

        public Shapes()
        {
            Pill = Make(PillRadius, 0f, Corners.All);
        }

        public Sprite Rounded => Fill(Corners.All);

        // A circle when square, a pill when stretched: the switch's track and knob, the slider's track and thumb.
        public Sprite Pill { get; }

        // A five-point star, filled or as a ring: the favorites' pin.
        public Sprite Star(bool filled) => filled ? (_star ??= MakeStar(false)) : (_starOutline ??= MakeStar(true));

        // A ">" with round ends; turned a quarter it points down.
        public Sprite Chevron => _chevron ??= MakeChevron();

        public Sprite Fill(Corners corners) => Box(corners, false);

        // White fading to clear from left to right: laid over a hue, it gives the picker's saturation.
        public Sprite WhiteAcross => _whiteAcross ??= Ramp(true, at => new Color(1f, 1f, 1f, 1f - at));

        // Black at the bottom fading to clear at the top: laid over that, it gives the brightness.
        public Sprite BlackUp => _blackUp ??= Ramp(false, at => new Color(0f, 0f, 0f, 1f - at));

        // Every hue from red round to red, left to right: the picker's hue strip.
        public Sprite Hues => _hues ??= Ramp(true, at => ColorMath.FromHsv(new Hsv(at * FullTurn, 1f, 1f)));

        // Which corners a box sprite rounds, so the pad's ring can copy the shape; a sprite the kit didn't make reads as square.
        public Corners CornersOf(Sprite sprite)
        {
            if (sprite == Pill) return Corners.All;
            foreach (KeyValuePair<(Corners, bool), Sprite> box in _boxes)
            {
                if (box.Value == sprite) return box.Key.Item1;
            }
            return Corners.None;
        }

        public Sprite Border(Corners corners) => Box(corners, true);

        public void Dispose()
        {
            foreach (Object made in _made)
            {
                if (made != null) Object.Destroy(made);
            }
            _made.Clear();
            _boxes.Clear();
        }

        private Sprite Box(Corners corners, bool outline)
        {
            if (!_boxes.TryGetValue((corners, outline), out Sprite sprite))
            {
                sprite = Make(Corner, outline ? Edge : 0f, corners);
                _boxes[(corners, outline)] = sprite;
            }
            return sprite;
        }

        // ring 0 fills the shape; above 0 draws only a border that many pixels wide.
        private Sprite Make(int radius, float ring, Corners corners)
        {
            int size = radius * Doubled + Doubled;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float round = IsRounded(corners, new Vector2Int(x, y), size) ? radius : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Coverage(new Vector2(x, y), new Vector2(size, round), ring)));
                }
            }
            texture.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(PixelCenter, PixelCenter), PixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            _made.Add(texture);
            _made.Add(sprite);
            return sprite;
        }

        private Sprite Ramp(bool across, Func<float, Color> colorAt)
        {
            int width = across ? RampSize : 1, height = across ? 1 : RampSize;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < RampSize; i++) texture.SetPixel(across ? i : 0, across ? 0 : i, colorAt(i / (RampSize - 1f)));
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(PixelCenter, PixelCenter), PixelsPerUnit);
            _made.Add(texture);
            _made.Add(sprite);
            return sprite;
        }

        // Each pixel's coverage is the share of its sub-samples inside the star, and outside the inner star for a ring.
        private Sprite MakeStar(bool outline)
        {
            var texture = new Texture2D(StarSize, StarSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float radius = StarSize * PixelCenter - Edge;
            Vector2[] outer = StarPolygon(radius);
            Vector2[] inner = outline ? StarPolygon(radius - StarRing) : null;
            for (int y = 0; y < StarSize; y++)
            {
                for (int x = 0; x < StarSize; x++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, StarCoverage(new Vector2(x, y), outer, inner)));
            }
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, StarSize, StarSize), new Vector2(PixelCenter, PixelCenter), PixelsPerUnit);
            _made.Add(texture);
            _made.Add(sprite);
            return sprite;
        }

        // Each pixel's coverage is the share of its sub-samples within half a stroke of either arm.
        private Sprite MakeChevron()
        {
            var texture = new Texture2D(ChevronSize, ChevronSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var tip = new Vector2(ChevronTip, ChevronSize * PixelCenter);
            var top = new Vector2(ChevronBack, ChevronSize - ChevronEnd);
            var bottom = new Vector2(ChevronBack, ChevronEnd);
            for (int y = 0; y < ChevronSize; y++)
            {
                for (int x = 0; x < ChevronSize; x++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, ChevronCoverage(new Vector2(x, y), tip, (top, bottom))));
            }
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, ChevronSize, ChevronSize), new Vector2(PixelCenter, PixelCenter), PixelsPerUnit);
            _made.Add(texture);
            _made.Add(sprite);
            return sprite;
        }

        private static float ChevronCoverage(Vector2 pixel, Vector2 tip, (Vector2 Top, Vector2 Bottom) ends)
        {
            int hits = 0;
            float reach = ChevronStroke * PixelCenter;
            for (int i = 0; i < StarSamples * StarSamples; i++)
            {
                var at = new Vector2(pixel.x + (i % StarSamples + PixelCenter) / StarSamples, pixel.y + (i / StarSamples + PixelCenter) / StarSamples);
                if (ToSegment(at, ends.Top, tip) <= reach || ToSegment(at, ends.Bottom, tip) <= reach) hits++;
            }
            return hits / (float)(StarSamples * StarSamples);
        }

        private static float ToSegment(Vector2 at, Vector2 a, Vector2 b)
        {
            Vector2 along = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(at - a, along) / along.sqrMagnitude);
            return (at - (a + along * t)).magnitude;
        }

        private static float StarCoverage(Vector2 pixel, Vector2[] outer, Vector2[] inner)
        {
            int hits = 0;
            for (int i = 0; i < StarSamples * StarSamples; i++)
            {
                var at = new Vector2(pixel.x + (i % StarSamples + PixelCenter) / StarSamples, pixel.y + (i / StarSamples + PixelCenter) / StarSamples);
                if (Inside(at, outer) && (inner == null || !Inside(at, inner))) hits++;
            }
            return hits / (float)(StarSamples * StarSamples);
        }

        // Points alternate between the outer radius and the inner one, starting at the top.
        private static Vector2[] StarPolygon(float radius)
        {
            var points = new Vector2[StarPoints];
            float center = StarSize * PixelCenter;
            for (int i = 0; i < StarPoints; i++)
            {
                float angle = (StarTop + i * StarTurn) * Mathf.Deg2Rad;
                float reach = i % Doubled == 0 ? radius : radius * StarInner;
                points[i] = new Vector2(center + Mathf.Cos(angle) * reach, center + Mathf.Sin(angle) * reach);
            }
            return points;
        }

        // Even-odd ray cast to the right.
        private static bool Inside(Vector2 at, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if ((a.y > at.y) != (b.y > at.y) && at.x < (b.x - a.x) * (at.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        // Texture rows count up from the bottom, so the top corners are the upper half.
        private static bool IsRounded(Corners corners, Vector2Int at, int size)
        {
            bool right = at.x * Doubled >= size, top = at.y * Doubled >= size;
            Corners quarter = top ? right ? Corners.TopRight : Corners.TopLeft : right ? Corners.BottomRight : Corners.BottomLeft;
            return (corners & quarter) != 0;
        }

        // Anti-aliased by the signed distance to the rounded edge (negative inside): the whole inside for a fill, the last ring pixels for a border.
        // shape is the texture's size, then this corner's radius, 0 for a square corner.
        private static float Coverage(Vector2 at, Vector2 shape, float ring)
        {
            float half = shape.x * PixelCenter, radius = shape.y;
            var p = new Vector2(Mathf.Abs(at.x + PixelCenter - half), Mathf.Abs(at.y + PixelCenter - half)) - new Vector2(half - radius, half - radius);
            float distance = Vector2.Max(p, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(p.x, p.y), 0f) - radius;
            float inside = Mathf.Clamp01(PixelCenter - distance);
            return ring <= 0f ? inside : inside * Mathf.Clamp01(distance + ring + PixelCenter);
        }
    }
}
