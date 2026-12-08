using System;
using System.Collections.Generic;

namespace Xui.Shared.Panel.Pad
{
    // A control's box on screen, y up as uGUI's world corners give it.
    public readonly struct NavBox
    {
        public readonly float XMin;
        public readonly float YMin;
        public readonly float XMax;
        public readonly float YMax;

        public NavBox(float xMin, float yMin, float xMax, float yMax)
        {
            XMin = xMin;
            YMin = yMin;
            XMax = xMax;
            YMax = yMax;
        }

        private const float Half = 0.5f;

        public float CenterX => (XMin + XMax) * Half;
        public float CenterY => (YMin + YMax) * Half;
    }

    // Where a pad press goes among the panel's own controls.
    public static class NavPick
    {
        // Leaning sideways costs double, so a control straight below beats a nearer one off to the side.
        private const float SidewaysWeight = 2f;

        // Any control on the move's own line beats every control off it, so a wide key goes to its neighbor rather than up to a nearer letter.
        private const float OffLine = 100000f;

        private const float MinAdvance = 1f;
        private const float TieBreak = 0.01f;

        // The index of the box the press lands on, or -1 when nothing lies that way; each part of the way is -1, 0 or 1 with y up.
        public static int Nearest(NavBox from, IReadOnlyList<NavBox> boxes, (int X, int Y) way)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < boxes.Count; i++)
            {
                float score = Score(from, boxes[i], way);
                if (score >= bestScore) continue;
                bestScore = score;
                best = i;
            }
            return best;
        }

        // After a rebuild the selection goes back to whatever now sits nearest the spot it was on.
        public static int Closest(float x, float y, IReadOnlyList<NavBox> boxes)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < boxes.Count; i++)
            {
                float distance = Square(boxes[i].CenterX - x) + Square(boxes[i].CenterY - y);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = i;
            }
            return best;
        }

        // Reading order: the topmost row first, then the leftmost on it; a new tab starts here.
        public static int First(IReadOnlyList<NavBox> boxes)
        {
            int best = -1;
            for (int i = 0; i < boxes.Count; i++)
                if (best < 0 || ReadsBefore(boxes[i], boxes[best])) best = i;
            return best;
        }

        public static bool ReadsBefore(NavBox a, NavBox b)
        {
            bool sameRow = a.YMin < b.YMax && b.YMin < a.YMax;
            return sameRow ? a.CenterX < b.CenterX : a.CenterY > b.CenterY;
        }

        // Rows are measured edge to edge, and sideways counts only the gap between the boxes, so a narrow switch on the next row beats a wide control two rows down (Ryan, 2026-12-07).
        // How far the centers sit apart sideways only breaks a tie.
        private static float Score(NavBox from, NavBox to, (int X, int Y) way)
        {
            float centerAlong = (to.CenterX - from.CenterX) * way.X + (to.CenterY - from.CenterY) * way.Y;
            if (centerAlong <= MinAdvance) return float.MaxValue;

            bool across = way.X != 0;
            float gap = Math.Max(0f, across ? (way.X > 0 ? to.XMin - from.XMax : from.XMin - to.XMax) : (way.Y > 0 ? to.YMin - from.YMax : from.YMin - to.YMax));
            float sideways = across ? Apart(from.YMin, from.YMax, to.YMin, to.YMax) : Apart(from.XMin, from.XMax, to.XMin, to.XMax);
            float centers = Math.Abs(across ? to.CenterY - from.CenterY : to.CenterX - from.CenterX);
            return gap + sideways * SidewaysWeight + centers * TieBreak + (sideways > 0f ? OffLine : 0f);
        }

        private static float Apart(float aMin, float aMax, float bMin, float bMax) => Math.Max(0f, Math.Max(bMin - aMax, aMin - bMax));

        private static float Square(float value) => value * value;
    }
}
