using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Storage;

namespace Xui.Shared.Runtime
{
    // Everything that needs the engine, made as one set, so a game clock never ends up beside a test log sink.
    public interface IRuntime
    {
        ILogSink CreateLogSink();

        IClock CreateClock();

        ISettingsStore CreatePrefsStore();

        IRightsPosts CreateRightsPosts();

        // Null on a client, and on a server until the mod's [ServerOnly] part has loaded.
        IServerFiles ServerFiles { get; }
    }
}
