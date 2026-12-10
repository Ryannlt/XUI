using System.Collections.Generic;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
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

        // A box with the asked corners rounded and the rest square, from the top left clockwise; a radius past half the shorter side makes a pill.
        // A square corner is its arc's points all on the corner, so every outline has as many points and a ring pairs an outer and an inner one.
        public static List<Vector2> Rounded(Rect rect, float radius, Corners rounded = Corners.All)
        {
            var corners = new[] { new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax, rect.yMin), new Vector2(rect.xMin, rect.yMin) };
            var flags = new[] { Corners.TopLeft, Corners.TopRight, Corners.BottomRight, Corners.BottomLeft };
            var points = new List<Vector2>();
            for (int i = 0; i < corners.Length; i++)
            {
                float round = (rounded & flags[i]) != 0 ? radius : 0f;
                Round(points, new[] { corners[(i + corners.Length - 1) % corners.Length], corners[i], corners[(i + 1) % corners.Length] }, round);
            }
            return points;
        }

        // The same shape moved in by band at right angles to every side, so a ring between the two is one width all round (Ryan, 2026-12-09).
        // Moving the slanted sides in by band sideways, as the top and bottom move, left them thinner by the slant's cosine.
        // The inner shape is shorter by two bands, so its lean shrinks in step and its sides stay parallel to the outer ones.
        public static (Rect Rect, float Lean) Inside(Rect rect, float lean, float band)
        {
            float height = rect.height;
            if (height <= band + band) return (new Rect(rect.center, Vector2.zero), 0f);

            float across = band * Mathf.Sqrt(height * height + lean * lean) / height;
            float shift = lean * band / height;
            var inner = new Rect(rect.xMin + shift + across, rect.yMin + band, rect.width - shift - across - shift - across, height - band - band);
            return (inner, lean * inner.height / height);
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
