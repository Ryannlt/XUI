using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Kit;

namespace Xui.Shared.Panel.Pad
{
    public enum FaceShape
    {
        Cross,
        Circle,
        Square,
        Triangle,
    }

    // Drawn at runtime for when the game's pad sheet isn't loaded, since the font has no such glyphs.
    public sealed class PadGlyphs
    {
        private const int Size = 32;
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

        private readonly Shapes _shapes;
        private readonly Dictionary<FaceShape, Sprite> _sprites = new();

        public PadGlyphs(Shapes shapes)
        {
            _shapes = shapes;
        }

        public Sprite Of(FaceShape shape)
        {
            if (_sprites.TryGetValue(shape, out Sprite sprite)) return sprite;

            Func<Vector2, bool> inside = InsideOf(shape);
            sprite = _shapes.Draw(Size, pixel => Coverage.Of(pixel, inside));
            _sprites[shape] = sprite;
            return sprite;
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
            return p => Coverage.Inside(p, outer) && !Coverage.Inside(p, inner);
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
    }
}
