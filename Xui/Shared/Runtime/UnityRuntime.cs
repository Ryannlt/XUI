using Xui.Shared.Game;
using Xui.Shared.Logging;

namespace Xui.Shared.Runtime
{
    public sealed class UnityRuntime : IRuntime
    {
        public ILogSink CreateLogSink() => new UnityLogSink();

        public IClock CreateClock() => new GameClock();
    }
}
