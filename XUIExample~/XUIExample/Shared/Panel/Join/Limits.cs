namespace XUIExample.Shared.Panel.Join
{
    // The numbers a command or setting takes. XUI draws a slider over them, and the server refuses anything outside.
    public readonly struct Limits
    {
        public Limits(double min, double max, double step = 1)
        {
            Min = min;
            Max = max;
            Step = step;
        }

        public double Min { get; }
        public double Max { get; }
        public double Step { get; }
    }
}
