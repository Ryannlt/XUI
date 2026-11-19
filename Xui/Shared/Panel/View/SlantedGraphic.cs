using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.View
{
    // Ryan's slanted buttons (2026-11-17): a parallelogram whose ends lean by Lean pixels, its top right and bottom left rounded by Radius (2026-11-18); the label stays straight.
    // A one-unit ring fading to clear softens the edge, as a sprite's anti-aliasing would.
    // Maskable, so a scrolling column clips it as it clips every other graphic.
    public sealed class SlantedGraphic : MaskableGraphic
    {
        private const float DefaultLean = 12f;
        private const float DefaultRadius = 8f;
        private const float Feather = 1f;

        public float Lean = DefaultLean;
        public float Radius = DefaultRadius;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            try
            {
                vh.Clear();
                List<Vector2> outline = SlantOutline.Points(GetPixelAdjustedRect(), Lean, Radius);
                Vector2 middle = SlantOutline.Middle(outline);
                Color32 fill = color;
                Color32 clear = new(fill.r, fill.g, fill.b, 0);
                vh.AddVert(middle, fill, Vector2.zero);
                foreach (Vector2 point in outline) vh.AddVert(point, fill, Vector2.zero);
                foreach (Vector2 point in outline) vh.AddVert(point + (point - middle).normalized * Feather, clear, Vector2.zero);
                Triangulate(vh, outline.Count);
            }
            catch (Exception)
            {
                // A drawing failure must not reach the game's UI loop; the button only loses its fill.
            }
        }

        // Vertex 0 is the middle, 1..n the outline and n+1..2n the faded ring outside it.
        private static void Triangulate(VertexHelper vh, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                vh.AddTriangle(0, 1 + i, 1 + next);
                vh.AddTriangle(1 + i, 1 + count + next, 1 + next);
                vh.AddTriangle(1 + i, 1 + count + i, 1 + count + next);
            }
        }
    }
}
