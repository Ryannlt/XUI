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

    // A pixel's opacity, the pixel named by its bottom left corner; a named type, since IL2CPP may hold no Func over a Vector2 returning a float.
    public delegate float PixelAlpha(Vector2 pixel);

    internal delegate Color PixelColor(int x, int y);

    // Every shape the panel draws, made at runtime as white 9-sliced sprites and tinted per Image: a mod ships no sprite for its panel.
    public sealed class Shapes : IDisposable
    {
        private const int Corner = 8;
        private const int PillRadius = 16;
        private const float Edge = 1f;
        private const float PixelsPerUnit = 100f;
        private const float PixelCenter = 0.5f;
        private const int Doubled = 2;
        private const int StarSize = 48;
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

        public Sprite Pill { get; }

        public Sprite Star(bool filled) => filled ? (_star ??= MakeStar(false)) : (_starOutline ??= MakeStar(true));

        public Sprite Chevron => _chevron ??= MakeChevron();

        public Sprite Fill(Corners corners) => Box(corners, false);

        // White fading to clear from left to right: laid over a hue, it gives the picker's saturation.
        public Sprite WhiteAcross => _whiteAcross ??= Ramp(true, at => new Color(1f, 1f, 1f, 1f - at));

        // Black at the bottom fading to clear at the top: laid over that, it gives the brightness.
        public Sprite BlackUp => _blackUp ??= Ramp(false, at => new Color(0f, 0f, 0f, 1f - at));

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

        // A white square sprite of a view's own; it lives as long as the kit, so the caller keeps it and never destroys it.
        public Sprite Draw(int size, PixelAlpha alphaAt) => Paint(new Vector2Int(size, size), (x, y) => White(alphaAt(new Vector2(x, y))));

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
            return Paint(new Vector2Int(size, size), (x, y) =>
            {
                float round = IsRounded(corners, new Vector2Int(x, y), size) ? radius : 0f;
                return White(BoxCoverage(new Vector2(x, y), new Vector2(size, round), ring));
            }, radius);
        }

        private Sprite Ramp(bool across, Func<float, Color> colorAt) =>
            Paint(across ? new Vector2Int(RampSize, 1) : new Vector2Int(1, RampSize), (x, y) => colorAt((across ? x : y) / (RampSize - 1f)));

        private Sprite MakeStar(bool outline)
        {
            float radius = StarSize * PixelCenter - Edge;
            Vector2[] outer = StarPolygon(radius);
            Vector2[] inner = outline ? StarPolygon(radius - StarRing) : null;
            return Draw(StarSize, pixel => Coverage.Of(pixel, at => Coverage.Inside(at, outer) && (inner == null || !Coverage.Inside(at, inner))));
        }

        // Every point within half a stroke of either arm.
        private Sprite MakeChevron()
        {
            var tip = new Vector2(ChevronTip, ChevronSize * PixelCenter);
            var top = new Vector2(ChevronBack, ChevronSize - ChevronEnd);
            var bottom = new Vector2(ChevronBack, ChevronEnd);
            float reach = ChevronStroke * PixelCenter;
            return Draw(ChevronSize, pixel => Coverage.Of(pixel, at => Coverage.ToSegment(at, top, tip) <= reach || Coverage.ToSegment(at, bottom, tip) <= reach));
        }

        // border is the 9-slice edge, 0 for a sprite that is never stretched.
        private Sprite Paint(Vector2Int size, PixelColor colorAt, float border = 0f)
        {
            var texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size.y; y++)
            {
                for (int x = 0; x < size.x; x++) texture.SetPixel(x, y, colorAt(x, y));
            }
            texture.Apply();
            SpriteMeshType mesh = border > 0f ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size.x, size.y), new Vector2(PixelCenter, PixelCenter), PixelsPerUnit, 0, mesh, new Vector4(border, border, border, border));
            _made.Add(texture);
            _made.Add(sprite);
            return sprite;
        }

        private static Color White(float alpha) => new(1f, 1f, 1f, alpha);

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

        // Texture rows count up from the bottom, so the top corners are the upper half.
        private static bool IsRounded(Corners corners, Vector2Int at, int size)
        {
            bool right = at.x * Doubled >= size, top = at.y * Doubled >= size;
            Corners quarter = top ? right ? Corners.TopRight : Corners.TopLeft : right ? Corners.BottomRight : Corners.BottomLeft;
            return (corners & quarter) != 0;
        }

        // Anti-aliased by the signed distance to the rounded edge (negative inside): the whole inside for a fill, the last ring pixels for a border.
        // shape is the texture's size, then this corner's radius, 0 for a square corner.
        private static float BoxCoverage(Vector2 at, Vector2 shape, float ring)
        {
            float half = shape.x * PixelCenter, radius = shape.y;
            var p = new Vector2(Mathf.Abs(at.x + PixelCenter - half), Mathf.Abs(at.y + PixelCenter - half)) - new Vector2(half - radius, half - radius);
            float distance = Vector2.Max(p, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(p.x, p.y), 0f) - radius;
            float inside = Mathf.Clamp01(PixelCenter - distance);
            return ring <= 0f ? inside : inside * Mathf.Clamp01(distance + ring + PixelCenter);
        }
    }
}
