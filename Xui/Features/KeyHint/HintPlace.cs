using UnityEngine;

namespace Xui.Features.KeyHint
{
    // Where a line goes beside the compass: the game stacks its lines away from the screen's edge, each a little further out as the circle widens.
    // Measured from the compass corner nearest the screen's, in the game's own UI units, and mirrored for the other corners.
    public readonly struct HintPlace
    {
        private const float FirstLine = 20f;
        private const float LineStep = 42f;
        private static readonly float[] Outward = { 272f, 304f, 325f, 334f };

        private HintPlace(Vector2 corner, Vector2 position)
        {
            Corner = corner;
            Position = position;
        }

        // 0 or 1 on each axis, as a RectTransform's anchor takes it.
        public Vector2 Corner { get; }

        public Vector2 Position { get; }

        public static HintPlace After(int lines, bool left, bool bottom)
        {
            float x = Outward[Mathf.Min(lines, Outward.Length - 1)];
            float y = FirstLine + lines * LineStep;
            return new HintPlace(new Vector2(left ? 0f : 1f, bottom ? 0f : 1f), new Vector2(left ? x : -x, bottom ? y : -y));
        }
    }
}
