
namespace Xui.Shared.Panel.Pad
{
    // Left and right on a slider move it a fiftieth of its range, as ClosingCircle's panel does; a whole-number slider moves at least one.
    public static class SliderStep
    {
        private const float Steps = 50f;

        public static float Of(float min, float max, bool wholeNumbers)
        {
            float step = (max - min) / Steps;
            if (!wholeNumbers) return step;
            float rounded = (float)System.Math.Round(step);
            return rounded < 1f ? 1f : rounded;
        }
    }
}
