using System.Collections.Generic;
using UnityEngine;

namespace Xui.Shared.Panel.View
{
    // The slanted button's outline, as the mockup's clip-path cuts a rounded box: the top left and bottom right are cut sharp, the top right and bottom left keep their round.
    // Points run clockwise from the top left; the shape is convex, so a fan from its middle fills it.
    public static class SlantOutline
    {
        public const int ArcSteps = 6;
        private const float Half = 0.5f;
        private const int Previous = 0;
        private const int At = 1;
        private const int Next = 2;

        public static List<Vector2> Points(Rect rect, float lean, float radius)
        {
            var topLeft = new Vector2(rect.xMin + lean, rect.yMax);
            var topRight = new Vector2(rect.xMax, rect.yMax);
            var bottomRight = new Vector2(rect.xMax - lean, rect.yMin);
            var bottomLeft = new Vector2(rect.xMin, rect.yMin);
            var points = new List<Vector2> { topLeft };
            Round(points, new[] { topLeft, topRight, bottomRight }, radius);
            points.Add(bottomRight);
            Round(points, new[] { bottomRight, bottomLeft, topLeft }, radius);
            return points;
        }

        public static Vector2 Middle(List<Vector2> points)
        {
            Vector2 sum = Vector2.zero;
            foreach (Vector2 point in points) sum += point;
            return sum / points.Count;
        }

        // The arc tangent to both edges at the middle point of corner; a radius too big for the shorter edge shrinks to fit half of it.
        private static void Round(List<Vector2> points, Vector2[] corner, float radius)
        {
            Vector2 toPrevious = corner[Previous] - corner[At], toNext = corner[Next] - corner[At];
            float halfAngle = Vector2.Angle(toPrevious, toNext) * Mathf.Deg2Rad * Half;
            float reach = Mathf.Min(radius / Mathf.Tan(halfAngle), Mathf.Min(toPrevious.magnitude, toNext.magnitude) * Half);
            float fitted = reach * Mathf.Tan(halfAngle);
            Vector2 bisector = (toPrevious.normalized + toNext.normalized).normalized;
            Vector2 center = corner[At] + bisector * (fitted / Mathf.Sin(halfAngle));
            float from = AngleOf(corner[At] + toPrevious.normalized * reach - center);
            float sweep = Mathf.DeltaAngle(from, AngleOf(corner[At] + toNext.normalized * reach - center));
            for (int i = 0; i <= ArcSteps; i++)
            {
                float angle = (from + sweep * i / ArcSteps) * Mathf.Deg2Rad;
                points.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * fitted);
            }
        }

        private static float AngleOf(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }
}
