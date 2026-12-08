using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Xui.Shared.Panel.Pad
{
    public enum FaceShape
    {
        Cross,
        Circle,
        Square,
        Triangle,
    }

    // A PlayStation pad's face button shapes, drawn at runtime as white sprites the hint tints: the game's own button sprites aren't reachable from a mod, and the font has no such glyphs.
    public sealed class PadGlyphs : IDisposable
    {
        private const int Size = 32;
        private const int Samples = 4;
        private const float Stroke = 3.4f;
        private const float Half = 0.5f;
        private const float CircleRadius = 9.5f;
        private const float SquareHalf = 8.5f;
        private const float CrossReach = 8f;
        private const float TriangleRadius = 11f;
        private const float TriangleDrop = 1.5f;
        private const int TriangleCorners = 3;
        private const float TriangleTurn = 120f;
        private const float TriangleTop = 90f;
        private const float Root2 = 1.4142135f;

        // A triangle's inradius is half its corner radius, so the inner corners sit twice the stroke closer.
        private const float StrokeToCorner = 2f;

        private readonly Dictionary<FaceShape, Sprite> _sprites = new();
        private readonly List<Object> _made = new();

        public Sprite Of(FaceShape shape)
        {
            if (!_sprites.TryGetValue(shape, out Sprite sprite)) _sprites[shape] = sprite = Make(InsideOf(shape));
            return sprite;
        }

        public void Dispose()
        {
            foreach (Object made in _made)
                if (made != null) Object.Destroy(made);
            _made.Clear();
            _sprites.Clear();
        }

        private static Func<Vector2, bool> InsideOf(FaceShape shape)
        {
            var center = new Vector2(Size * Half, Size * Half);
            switch (shape)
            {
                case FaceShape.Circle: return p => Mathf.Abs((p - center).magnitude - CircleRadius) < Stroke * Half;
                case FaceShape.Square: return p => Mathf.Abs(Mathf.Max(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - SquareHalf) < Stroke * Half;
                case FaceShape.Triangle: return TriangleRing(center + Vector2.down * TriangleDrop);
                default: return p => NearDiagonal(p - center);
            }
        }

        private static bool NearDiagonal(Vector2 p)
        {
            if (Mathf.Abs(p.x) > CrossReach || Mathf.Abs(p.y) > CrossReach) return false;
            return Mathf.Abs(p.x - p.y) / Root2 < Stroke * Half || Mathf.Abs(p.x + p.y) / Root2 < Stroke * Half;
        }

        // Inside the outer triangle and outside one shrunk toward the middle by the stroke.
        private static Func<Vector2, bool> TriangleRing(Vector2 center)
        {
            Vector2[] outer = Triangle(center, TriangleRadius);
            Vector2[] inner = Triangle(center, TriangleRadius - Stroke * StrokeToCorner);
            return p => Inside(p, outer) && !Inside(p, inner);
        }

        private static Vector2[] Triangle(Vector2 center, float radius)
        {
            var points = new Vector2[TriangleCorners];
            for (int i = 0; i < TriangleCorners; i++)
            {
                float angle = (TriangleTop + i * TriangleTurn) * Mathf.Deg2Rad;
                points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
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

        // Each pixel's alpha is the share of its sub-samples inside the shape.
        private Sprite Make(Func<Vector2, bool> inside)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, Coverage(new Vector2(x, y), inside)));
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(Half, Half));
            _made.Add(texture);
            _made.Add(sprite);
            return sprite;
        }

        private static float Coverage(Vector2 pixel, Func<Vector2, bool> inside)
        {
            int hits = 0;
            for (int i = 0; i < Samples * Samples; i++)
                if (inside(new Vector2(pixel.x + (i % Samples + Half) / Samples, pixel.y + (i / Samples + Half) / Samples))) hits++;
            return hits / (float)(Samples * Samples);
        }
    }
}
