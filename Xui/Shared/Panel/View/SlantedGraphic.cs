using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Kit;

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

        // Above zero only a band this wide is drawn along the inside of the rect: the pad selection's outline, and an armed confirm.
        public float Ring;

        // A box with no lean whose Rounded corners round by Radius: the pad's outline around a pill, a rounded box or a box rounded only at the bottom.
        public bool Boxed;
        public Corners Rounded = Corners.All;

        public void SetRing(float band)
        {
            if (Mathf.Approximately(Ring, band)) return;
            Ring = band;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            try
            {
                vh.Clear();
                if (Ring > 0f) PopulateRing(vh);
                else PopulateFill(vh);
            }
            catch (Exception)
            {
                // A drawing failure must not reach the game's UI loop; the button only loses its fill.
            }
        }

        private void PopulateFill(VertexHelper vh)
        {
            List<Vector2> outline = Outline(GetPixelAdjustedRect(), Lean, Radius);
            Vector2 middle = SlantOutline.Middle(outline);
            Color32 fill = color;
            Color32 clear = new(fill.r, fill.g, fill.b, 0);
            vh.AddVert(middle, fill, Vector2.zero);
            foreach (Vector2 point in outline) vh.AddVert(point, fill, Vector2.zero);
            foreach (Vector2 point in outline) vh.AddVert(point + (point - middle).normalized * Feather, clear, Vector2.zero);
            Triangulate(vh, outline.Count);
        }

        // The same outline twice, the outer one with its round grown by the band, so both have the same points and pair up into quads.
        private void PopulateRing(VertexHelper vh)
        {
            Rect rect = GetPixelAdjustedRect();
            (Rect inside, float innerLean) = SlantOutline.Inside(rect, Boxed ? 0f : Lean, Ring);
            List<Vector2> outer = Outline(rect, Lean, Radius + Ring);
            List<Vector2> inner = Outline(inside, innerLean, Radius);
            foreach (Vector2 point in inner) vh.AddVert(point, color, Vector2.zero);
            foreach (Vector2 point in outer) vh.AddVert(point, color, Vector2.zero);
            int count = inner.Count;
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                vh.AddTriangle(i, count + i, count + next);
                vh.AddTriangle(i, count + next, next);
            }
        }

        private List<Vector2> Outline(Rect rect, float lean, float radius) => Boxed ? SlantOutline.Rounded(rect, radius, Rounded) : SlantOutline.Points(rect, lean, radius);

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
