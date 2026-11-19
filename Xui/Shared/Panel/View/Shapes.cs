using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.View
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

        private readonly List<Object> _made = new();
        private readonly Dictionary<(Corners, bool), Sprite> _boxes = new();

        public Shapes()
        {
            Pill = Make(PillRadius, 0f, Corners.All);
        }

        public Sprite Rounded => Fill(Corners.All);
        public Sprite Outline => Border(Corners.All);

        // A circle when square, a pill when stretched: the switch's track and knob, the slider's track and thumb.
        public Sprite Pill { get; }

        public Sprite Fill(Corners corners) => Box(corners, false);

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
