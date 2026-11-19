using Xui.Shared.Game;
using Xui.Shared.Logging;

namespace Xui.Shared.Runtime
{
    // Everything that needs the engine, made as one set, so a game clock never ends up beside a test log sink.
    public interface IRuntime
    {
        ILogSink CreateLogSink();

        IClock CreateClock();
    }
}
