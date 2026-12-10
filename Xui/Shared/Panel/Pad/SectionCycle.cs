namespace Xui.Shared.Panel.Pad
{
    // Which section L2 or R2 goes to: it wraps like the tabs, and with none on, R2 starts at the first and L2 at the last.
    public static class SectionCycle
    {
        public const int None = -1;
        private const int Fewest = 2;

        public static int Next(int current, int count, int step)
        {
            if (count < Fewest || step == 0) return None;
            if (current < 0 || current >= count) return step > 0 ? 0 : count - 1;
            return ((current + step) % count + count) % count;
        }
    }
}
