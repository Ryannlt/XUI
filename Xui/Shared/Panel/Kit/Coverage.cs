using System;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    // How much of a pixel a drawn shape covers, and the plane geometry the shapes are made of.
    public static class Coverage
    {
        private const int Samples = 4;
        private const float Half = 0.5f;

        // The share of the pixel's sub-samples inside the shape, which softens its edge.
        public static float Of(Vector2 pixel, Func<Vector2, bool> inside)
        {
            int hits = 0;
            for (int i = 0; i < Samples * Samples; i++)
            {
                if (inside(new Vector2(pixel.x + (i % Samples + Half) / Samples, pixel.y + (i / Samples + Half) / Samples))) hits++;
            }
            return hits / (float)(Samples * Samples);
        }

        // Even-odd ray cast to the right.
        public static bool Inside(Vector2 at, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if ((a.y > at.y) != (b.y > at.y) && at.x < (b.x - a.x) * (at.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        public static float ToSegment(Vector2 at, Vector2 from, Vector2 to)
        {
            Vector2 along = to - from;
            float t = Mathf.Clamp01(Vector2.Dot(at - from, along) / Mathf.Max(along.sqrMagnitude, float.Epsilon));
            return Vector2.Distance(at, from + along * t);
        }
    }
}
